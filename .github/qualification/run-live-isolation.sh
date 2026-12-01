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
    "${compound[@]}" down --volumes > "$run/teardown.log" 2>&1 || outcome=1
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
sha256sum SOURCE.tar.gz "$QUALIFICATION_CLI" "$run/cli/claimcore.dll"
"$QUALIFICATION_CLI" version --json
bash deployment/configure-local.sh "$run/config" "Synthetic qualification owner" Etc/UTC 28457 29457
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
result=0
timeout -k 5s 12m node .github/qualification/live-isolation.mjs > "$run/field.private.log" 2>&1 || result=$?
# Only emit the harness's closed summaries. Provider output and browser diagnostics stay in the fixture.
awk '/^\{"(name|failure)":/' "$run/field.private.log"
exit "$result"
