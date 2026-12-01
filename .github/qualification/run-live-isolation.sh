#!/usr/bin/env bash
set -euo pipefail

run=$(mktemp -d)
export ISOLATION_RUN="$run"
export QUALIFICATION_CLI="$run/cli/claimcore"
compound=(docker compose --env-file "$run/config/compose.env" --env-file "$run/streaming.env"
  -f deployment/compose.yaml -f deployment/streaming/compose.yaml
  -f deployment/streaming/qualification.compose.yaml)
cleanup() {
  local outcome=$?
  if [[ -f "$run/streaming.env" ]]; then
    if "${compound[@]}" down --volumes > "$run/teardown.log" 2>&1; then
      printf '%s\n' '{"name":"compose_teardown","success":true}'
    else
      outcome=1
    fi
  fi
  sudo rm -r -- "$run" || outcome=1
  exit "$outcome"
}
trap cleanup EXIT

export CLAIMCORE_ACCEPTANCE_BROWSER_ENGINE=chromium
bash eng/verify.sh browsers
dotnet publish src/ClaimCore.Cli/ClaimCore.Cli.fsproj -c Release --self-contained false \
  -p:ClaimCoreCliReleaseRid=linux-x64 -p:RestoreLockedMode=true --output "$run/cli"
bash eng/source-archive.sh SOURCE.tar.gz
git rev-parse HEAD HEAD^{tree}
sha256sum SOURCE.tar.gz deployment/Dockerfile "$QUALIFICATION_CLI" "$run/cli/claimcore.dll"
"$QUALIFICATION_CLI" version --json
bash deployment/configure-local.sh "$run/config" "Synthetic qualification owner" Etc/UTC 28457 29457
sudo install -m 600 -o "$(id -u)" -g "$(id -g)" "$run/config/identity/realm/claimcore.json" "$run/realm.private"
mkdir -m 700 "$run/proxy" "$run/relay"
bash deployment/streaming/configure-correlation.sh "$run/correlation"
cp "$run/config/web/"{ca.pem,server.key,server.pem} "$run/proxy/"
openssl req -new -newkey rsa:2048 -nodes -sha256 -subj '/CN=Synthetic relay' \
  -addext 'subjectAltName=DNS:relay' -addext 'extendedKeyUsage=serverAuth' \
  -keyout "$run/relay/server.key" -out "$run/relay/server.csr" >/dev/null 2>&1
openssl x509 -req -in "$run/relay/server.csr" -CA "$run/config/ca.pem" \
  -CAkey "$run/config/ca.key" -CAcreateserial -days 2 -sha256 -copy_extensions copy \
  -out "$run/relay/server.pem" >/dev/null 2>&1
printf '%s\n' "CLAIMCORE_STREAMING_DIR=$PWD/deployment/streaming" "CLAIMCORE_PROXY_TLS_DIR=$run/proxy" \
  "CLAIMCORE_PROXY_TLS_NAME=localhost" "CLAIMCORE_METRICS_PORT=29467" \
  "CLAIMCORE_RELAY_DIR=$run/relay" "CLAIMCORE_EDGE_CORRELATION_DIR=$run/correlation" > "$run/streaming.env"
printf '127.0.0.1 identity.localhost\n' | sudo tee -a /etc/hosts >/dev/null
"${compound[@]}" build web identity
"${compound[@]}" up -d --no-build
web=$("${compound[@]}" ps -q web)
docker inspect "$web" --format '{{.Image}}'
docker cp "$web:/app/claimcore-server.dll" "$run/host.dll"
docker cp "$web:/app/wwwroot/index.html" "$run/web.html"
sha256sum "$run/host.dll" "$run/web.html"
result=0
timeout -k 5s 12m node --input-type=module - > "$run/field.private.log" 2>&1 <<'JS' || result=$?
try {
  await import("./.github/qualification/live-isolation.mjs");
} catch (error) {
  const match=String(error?.stack??"").match(/live-isolation\.mjs:(\d+)/);
  const code=typeof error?.code==="string"&&/^[A-Z_]{1,36}$/.test(error.code)?error.code:null;
  console.error(JSON.stringify({failure:{type:error?.name,code,line:match?.[1]??null}}));
  process.exitCode=1;
}
JS
# Only emit the harness's closed summaries. Provider output and browser diagnostics stay in the fixture.
awk '/^\{"(name|failure)":/' "$run/field.private.log"
exit "$result"
