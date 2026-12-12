#!/usr/bin/env bash
# Fresh local evaluation inputs. Refuse existing paths; never reset a directory or database.
set -euo pipefail
umask 077
configuration="${1:?Usage: configure-local.sh NEW_ABSOLUTE_DIRECTORY OWNER_DISPLAY_NAME [IANA_ZONE [WEB_PORT IDENTITY_PORT]]}"
owner_display_name="${2:?Enter an authored owner display name.}"
zone="${3:-Etc/UTC}"
web_port="${4:-5443}"
identity_port="${5:-5444}"
[[ $# -le 5 && "${configuration}" == /* && ! -e "${configuration}" && ! -L "${configuration}" ]] || {
  printf 'Use a new absolute configuration directory.\n' >&2; exit 2;
}
[[ "${owner_display_name}" != *$'\n'* && "${owner_display_name}" != *$'\r'* ]] || exit 2
[[ "${configuration}" != *$'\n'* && "${configuration}" != *$'\r'* && "${zone}" =~ ^[A-Za-z0-9_+/-]+$ ]] || exit 2
for port in "${web_port}" "${identity_port}"; do
  [[ "${port}" =~ ^[1-9][0-9]{0,4}$ && "${port}" -le 65535 ]] || exit 2
done
[[ "${web_port}" != "${identity_port}" ]] || exit 2
for tool in openssl docker node; do
  command -v "${tool}" >/dev/null || { printf 'Required tool is unavailable: %s\n' "${tool}" >&2; exit 2; }
done
if ! openssl_x509_help="$(openssl x509 -help 2>&1)" || [[ "${openssl_x509_help}" != *-copy_extensions* ]]; then
  printf 'Certificate setup requires openssl x509 with -copy_extensions. Select a compatible OpenSSL on PATH.\n' >&2
  exit 2
fi
script_path="${BASH_SOURCE[0]}"
if [[ "${script_path}" != */* ]]; then script_path="./${script_path}"; fi
root="$(CDPATH='' cd -- "${script_path%/*}/.." && pwd)"
postgres_image="$(node --input-type=module - "${root}/db/postgresql-baseline.json" <<'JAVASCRIPT'
import { readFileSync } from "node:fs";
const { supportedMajors } = JSON.parse(readFileSync(process.argv[2], "utf8"));
const image = supportedMajors?.length === 1 && supportedMajors[0].containerImage;
if (typeof image !== "string" || !/^postgres:[1-9][0-9]*\.[0-9]+@sha256:[0-9a-f]{64}$/u.test(image)) {
  throw new Error("The PostgreSQL baseline must contain one digest-pinned image.");
}
process.stdout.write(image);
JAVASCRIPT
)"
uuid() {
  local hex
  hex="$(openssl rand -hex 16)"
  printf '%s-%s-%s-%s-%s' "${hex:0:8}" "${hex:8:4}" "${hex:12:4}" "${hex:16:4}" "${hex:20:12}"
}

project="claimcore-$(openssl rand -hex 8)"
mkdir -m 700 "${configuration}"
mkdir -m 700 "${configuration}/key-ring"
openssl rand -out "${configuration}/data.key" 32
for directory in postgres witness identity identity/realm web administration; do mkdir -m 755 "${configuration}/${directory}"; done
openssl req -x509 -newkey rsa:3072 -nodes -sha256 -days 365 -subj '/CN=ClaimCore local evaluation CA' \
  -addext 'basicConstraints=critical,CA:TRUE' -addext 'keyUsage=critical,keyCertSign,cRLSign' \
  -keyout "${configuration}/ca.key" -out "${configuration}/ca.pem" >/dev/null 2>&1
leaf() {
  local directory="$1" names="$2"
  openssl req -new -newkey rsa:2048 -nodes -sha256 -subj '/CN=ClaimCore local evaluation' \
    -addext "subjectAltName=${names}" -addext 'extendedKeyUsage=serverAuth' \
    -keyout "${configuration}/${directory}/server.key" -out "${configuration}/${directory}/server.csr" >/dev/null 2>&1
  openssl x509 -req -in "${configuration}/${directory}/server.csr" -CA "${configuration}/ca.pem" \
    -CAkey "${configuration}/ca.key" -CAcreateserial -days 30 -sha256 -copy_extensions copy \
    -out "${configuration}/${directory}/server.pem" >/dev/null 2>&1
  rm "${configuration}/${directory}/server.csr"
}
leaf postgres 'DNS:postgres'
leaf witness 'DNS:witness'
leaf identity 'DNS:identity.localhost'
leaf web 'DNS:localhost'
openssl pkcs12 -export -in "${configuration}/web/server.pem" -inkey "${configuration}/web/server.key" \
  -certfile "${configuration}/ca.pem" -passout pass: -out "${configuration}/web/server.pfx" >/dev/null 2>&1
superuser_password="$(openssl rand -hex 32)"
owner_password="$(openssl rand -hex 32)"
runtime_password="$(openssl rand -hex 32)"
witness_superuser="$(openssl rand -hex 32)"
witness_owner="$(openssl rand -hex 32)"
witness_runtime="$(openssl rand -hex 32)"
web_secret="$(openssl rand -hex 32)"
service_secret="$(openssl rand -hex 32)"
owner_login="$(openssl rand -hex 32)"
owner_subject="$(uuid)"
printf '%s' "${superuser_password}" >"${configuration}/postgres/superuser.password"
printf '%s' "${owner_password}" >"${configuration}/postgres/owner.password"
printf '%s' "${runtime_password}" >"${configuration}/postgres/runtime.password"
printf '%s' "${web_secret}" >"${configuration}/web/client.secret"
printf '%s' "${service_secret}" >"${configuration}/service-client.secret"
printf '%s\n' "${owner_login}" >"${configuration}/owner-login.password"
printf '%s\n' "Host=postgres;Database=claimcore;Username=claimcore_owner;Password=${owner_password};SSL Mode=VerifyFull;Root Certificate=/etc/claimcore/ca.pem" >"${configuration}/administration/owner.connection"
printf '%s\n' "Host=postgres;Database=claimcore;Username=claimcore_runtime;Password=${runtime_password};SSL Mode=VerifyFull;Root Certificate=/etc/claimcore/runtime/ca.pem;Timeout=3;Command Timeout=10;Cancellation Timeout=500" >"${configuration}/web/runtime.connection"
printf '%s' "${witness_superuser}" >"${configuration}/witness/superuser.password"
printf '%s' "${witness_owner}" >"${configuration}/witness/owner.password"
printf '%s' "${witness_runtime}" >"${configuration}/witness/runtime.password"
printf '%s\n' "Host=witness;Database=witness;Username=claimcore_witness_owner;Password=${witness_owner};SSL Mode=VerifyFull;Root Certificate=/etc/claimcore/ca.pem" >"${configuration}/administration/witness.connection"
printf '%s\n' "Host=witness;Database=witness;Username=claimcore_witness_runtime;Password=${witness_runtime};SSL Mode=VerifyFull;Root Certificate=/etc/claimcore/runtime/ca.pem;Timeout=3;Command Timeout=5" >"${configuration}/web/witness.connection"
cp "${configuration}/ca.pem" "${configuration}/web/ca.pem"
cp "${configuration}/ca.pem" "${configuration}/administration/ca.pem"
cat >"${configuration}/identity/realm/claimcore.json" <<JSON
{"realm":"claimcore","enabled":true,"sslRequired":"all","loginWithEmailAllowed":false,"displayName":"ClaimCore","loginTheme":"claimcore","internationalizationEnabled":true,"supportedLocales":["en","lv","ar","ko","zh-Hans","zh-Hant","ja","es","de"],"defaultLocale":"en","clients":[
{"clientId":"claimcore-web","enabled":true,"publicClient":false,"secret":"${web_secret}","standardFlowEnabled":true,"directAccessGrantsEnabled":false,"redirectUris":["https://localhost:${web_port}/signin-oidc"],"attributes":{"pkce.code.challenge.method":"S256","post.logout.redirect.uris":"https://localhost:${web_port}/"}},
{"clientId":"claimcore-cli","enabled":true,"publicClient":true,"standardFlowEnabled":true,"directAccessGrantsEnabled":false,"redirectUris":["http://127.0.0.1"],"attributes":{"pkce.code.challenge.method":"S256"},"protocolMappers":[{"name":"api","protocol":"openid-connect","protocolMapper":"oidc-audience-mapper","config":{"included.custom.audience":"claimcore-api","id.token.claim":"false","access.token.claim":"true"}},{"name":"claimcore-principal","protocol":"openid-connect","protocolMapper":"oidc-hardcoded-claim-mapper","config":{"claim.name":"claimcore_principal","claim.value":"human","jsonType.label":"String","id.token.claim":"false","access.token.claim":"true"}}]},
{"clientId":"claimcore-service","enabled":true,"publicClient":false,"secret":"${service_secret}","serviceAccountsEnabled":true,"standardFlowEnabled":false,"directAccessGrantsEnabled":false,"protocolMappers":[{"name":"api","protocol":"openid-connect","protocolMapper":"oidc-audience-mapper","config":{"included.custom.audience":"claimcore-api","id.token.claim":"false","access.token.claim":"true"}},{"name":"claimcore-principal","protocol":"openid-connect","protocolMapper":"oidc-hardcoded-claim-mapper","config":{"claim.name":"claimcore_principal","claim.value":"service","jsonType.label":"String","id.token.claim":"false","access.token.claim":"true"}}]}
],"users":[{"id":"${owner_subject}","username":"owner","enabled":true,"email":"owner@example.test","emailVerified":true,"firstName":"Local","lastName":"Owner","requiredActions":[],"credentials":[{"type":"password","value":"${owner_login}","temporary":false}]}]}
JSON
cat >"${configuration}/web.env" <<ENV
CLAIMCORE_CONNECTION_FILE=/etc/claimcore/runtime/runtime.connection
CLAIMCORE_WITNESS_CONNECTION_FILE=/etc/claimcore/runtime/witness.connection
CLAIMCORE_DATA_KEY_FILE=/run/claimcore/data.key
CLAIMCORE_WEB_CERTIFICATE_PATH=/etc/claimcore/runtime/server.pfx
CLAIMCORE_WEB_KEY_RING_DIRECTORY=/var/lib/claimcore/key-ring
CLAIMCORE_WEB_ORIGIN=https://localhost:${web_port}
CLAIMCORE_WEB_LISTEN_ADDRESS=0.0.0.0
CLAIMCORE_WEB_LISTEN_PORT=5443
CLAIMCORE_WEB_PROBE_CA_CERT_FILE=/etc/claimcore/runtime/ca.pem
CLAIMCORE_OIDC_ISSUER=https://identity.localhost:${identity_port}/realms/claimcore
CLAIMCORE_OIDC_CLIENT_ID=claimcore-web
CLAIMCORE_OIDC_CLIENT_SECRET_FILE=/etc/claimcore/runtime/client.secret
CLAIMCORE_OIDC_API_AUDIENCE=claimcore-api
CLAIMCORE_OIDC_CLI_CLIENT_ID=claimcore-cli
CLAIMCORE_OIDC_SERVICE_CLIENT_IDS=claimcore-service
CLAIMCORE_OIDC_CA_CERT_FILE=/etc/claimcore/runtime/ca.pem
ENV
# Escape dotenv syntax and interpolation while retaining the exact host path.
dotenv_configuration="${configuration//\\/\\\\}"
dotenv_configuration="${dotenv_configuration//\"/\\\"}"
dotenv_configuration="${dotenv_configuration//\$/\$\$}"
printf 'CLAIMCORE_CONFIG_DIR="%s"\n' "${dotenv_configuration}" >"${configuration}/compose.env"
printf 'CLAIMCORE_COMPOSE_PROJECT=%s\nCLAIMCORE_BUSINESS_ZONE=%s\nCLAIMCORE_HOST_PORT=%s\nCLAIMCORE_IDENTITY_PORT=%s\n' "${project}" "${zone}" "${web_port}" "${identity_port}" >>"${configuration}/compose.env"
# Owner identity is public configuration; initialize mints the operation identity in its transaction.
dotenv_owner_name="${owner_display_name//\\/\\\\}"
dotenv_owner_name="${dotenv_owner_name//\"/\\\"}"
dotenv_owner_name="${dotenv_owner_name//\$/\$\$}"
printf 'CLAIMCORE_OWNER_SUBJECT=%s\nCLAIMCORE_OWNER_NAME="%s"\n' "${owner_subject}" "${dotenv_owner_name}" >>"${configuration}/compose.env"
# Public CLI settings only; argv and JSON serialization preserve the exact host path.
node --input-type=module - "${configuration}" "${web_port}" "${identity_port}" <<'JAVASCRIPT'
import { mkdirSync, writeFileSync } from "node:fs";
import path from "node:path";
const [configuration, webPort, identityPort] = process.argv.slice(2);
const profileDirectory = path.join(configuration, "cli", "claimcore");
mkdirSync(profileDirectory, { recursive: true, mode: 0o700 });
writeFileSync(path.join(profileDirectory, "profile.json"), JSON.stringify({
  serviceUrl: `https://localhost:${webPort}/`,
  issuer: `https://identity.localhost:${identityPort}/realms/claimcore`,
  clientId: "claimcore-cli",
  authMode: "interactive",
  serviceTrustRootFile: path.join(configuration, "ca.pem"),
  oidcTrustRootFile: path.join(configuration, "ca.pem"),
}, null, 2) + "\n", { mode: 0o600, flag: "wx" });
JAVASCRIPT
if command -v certutil >/dev/null 2>&1; then
  mkdir -m 700 "${configuration}/browser-profile"
  certutil -N --empty-password -d "sql:${configuration}/browser-profile"
  certutil -A -d "sql:${configuration}/browser-profile" -n 'ClaimCore evaluation CA' -t 'C,,' -i "${configuration}/ca.pem"
  certutil -L -d "sql:${configuration}/browser-profile" -n 'ClaimCore evaluation CA' >/dev/null
  printf 'Created isolated Firefox profile: %s/browser-profile\n' "${configuration}"
else
  printf 'certutil is unavailable. After installing NSS tools, run these exact Bash commands:\n'
  printf 'mkdir -m 700 %q\n' "${configuration}/browser-profile"
  printf 'certutil -N --empty-password -d %q\n' "sql:${configuration}/browser-profile"
  printf 'certutil -A -d %q -n %q -t %q -i %q\n' "sql:${configuration}/browser-profile" 'ClaimCore evaluation CA' 'C,,' "${configuration}/ca.pem"
  printf 'certutil -L -d %q\n' "sql:${configuration}/browser-profile"
fi
claimcore_uid="$(id -u)"
claimcore_gid="$(id -g)"
printf 'CLAIMCORE_UID=%s\nCLAIMCORE_GID=%s\n' "${claimcore_uid}" "${claimcore_gid}" >>"${configuration}/compose.env"
# ClaimCore runs as the configuring user; only PostgreSQL/Keycloak require different owners.
# Only this newly created directory is mounted. The helper has no network or persistent data.
mount_configuration="${configuration//\"/\"\"}"
docker run --rm --name "${project}-permissions" --label claimcore.configuration="${project}" \
  --network none --read-only --mount "type=bind,\"source=${mount_configuration}\",target=/config" \
  --user 0 --entrypoint /bin/sh "${postgres_image}" \
  -c 'set -eu; chown -R 999:999 /config/postgres /config/witness; chown -R 1000:1000 /config/identity'
unset superuser_password owner_password runtime_password witness_superuser witness_owner witness_runtime web_secret service_secret owner_login
printf 'Created fresh local configuration. Username: owner. Password file: %s/owner-login.password\n' "${configuration}"
printf 'Use the isolated browser profile and public CA. Leaf certificates expire after 30 days.\n'
printf 'CLI setup in Bash\nclaimcore() { XDG_CONFIG_HOME=%q XDG_STATE_HOME=%q command claimcore "$@"; }\nclaimcore configure --show\n' \
  "${configuration}/cli" "${configuration}/cli-state"
printf 'Prepare source: bash eng/source-archive.sh SOURCE.tar.gz\nStart in Bash: docker compose --env-file %q -f deployment/compose.yaml up --build -d\n' "${configuration}/compose.env"
