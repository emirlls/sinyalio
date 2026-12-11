#!/usr/bin/env bash
# Ships Sinyalio to the production server from a developer machine (Git Bash on Windows, Linux or macOS).
#
#   deploy/deploy.sh setup              upload deploy/ and run server/app-setup.sh (once, and after changing it)
#   deploy/deploy.sh api                build the API image on the server and restart the stack
#   deploy/deploy.sh web                build the web client here and publish it
#   deploy/deploy.sh all                api, then web (the default)
#   deploy/deploy.sh origin-cert FILE   install the Cloudflare Origin CA certificate (PEM) and reload nginx
#   deploy/deploy.sh rotate-secrets     new passwords and signing certificate (everyone signs in again)
#   deploy/deploy.sh status             containers, health and disk
#
# The working tree is shipped as it is (tracked plus untracked, non-ignored files); the image tag and the web
# release are named after the commit, with -dirty when there are uncommitted changes.
# Settings: DEPLOY_HOST (required), DEPLOY_PORT, DEPLOY_USER, DEPLOY_KEY, WEB_DIR (path of the web client checkout,
# built with npm into dist/). First setup only: DEPLOY_DOMAIN (web host, e.g. sinyalio.example.com.tr) and
# DEPLOY_API_DOMAIN (API host, default api.<DEPLOY_DOMAIN>), and optionally DEPLOY_MAIL_FROM (sender address,
# default noreply@<DEPLOY_DOMAIN>). The web build takes the API address from the server.
set -euo pipefail

API_REPO="$(cd "$(dirname "$0")/.." && pwd)"
WEB_REPO="${WEB_DIR:-$API_REPO/../sinyalio-ui}"
HOST="${DEPLOY_HOST:?set DEPLOY_HOST to the server address}"
PORT="${DEPLOY_PORT:-22}"
USER_NAME="${DEPLOY_USER:-deploy}"
KEY="${DEPLOY_KEY:-$HOME/.ssh/sinyalio_ed25519}"
# The known-hosts path is explicit: Git Bash's ssh derives its own home folder, which breaks on non-ASCII user names.
KNOWN_HOSTS=(-o UserKnownHostsFile="$HOME/.ssh/known_hosts")
SSH_OPTS=(-p "$PORT" -i "$KEY" -o IdentitiesOnly=yes -o ServerAliveInterval=30 "${KNOWN_HOSTS[@]}")

log() { printf '\n==> %s\n' "$*"; }
remote() { ssh "${SSH_OPTS[@]}" "$USER_NAME@$HOST" "$@"; }
upload() { scp -q -P "$PORT" -i "$KEY" -o IdentitiesOnly=yes "${KNOWN_HOSTS[@]}" "$1" "$USER_NAME@$HOST:$2"; }

revision() {
  local rev
  rev="$(git -C "$1" rev-parse --short=12 HEAD)"
  [[ -z "$(git -C "$1" status --porcelain)" ]] || rev="$rev-dirty"
  echo "$rev"
}

# Tracked and untracked-but-not-ignored files, so local build output and secrets never leave the machine.
pack() {
  (cd "$1" && git ls-files -z --cached --others --exclude-standard | tar --null -T - -czf "$2")
}

deploy_setup() {
  log "Uploading deploy/ and running app-setup.sh"
  local archive
  archive="$(mktemp)"
  tar -C "$API_REPO/deploy" -czf "$archive" .
  upload "$archive" /tmp/sinyalio-deploy.tar.gz
  rm -f "$archive"
  remote "set -e; rm -rf /tmp/sinyalio-deploy; mkdir -p /tmp/sinyalio-deploy
    tar -xzf /tmp/sinyalio-deploy.tar.gz -C /tmp/sinyalio-deploy
    sudo DOMAIN='${DEPLOY_DOMAIN:-}' API_DOMAIN='${DEPLOY_API_DOMAIN:-}' MAIL_FROM_ADDRESS='${DEPLOY_MAIL_FROM:-}' bash /tmp/sinyalio-deploy/server/app-setup.sh
    rm -rf /tmp/sinyalio-deploy /tmp/sinyalio-deploy.tar.gz"
}

deploy_api() {
  local tag archive
  tag="$(revision "$API_REPO")"
  log "API $tag: uploading sources"
  archive="$(mktemp)"
  pack "$API_REPO" "$archive"
  upload "$archive" "/tmp/sinyalio-api-$tag.tar.gz"
  rm -f "$archive"

  log "API $tag: building and starting on the server"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
app=/opt/sinyalio
compose=(docker compose -f "$app/compose.yml" --env-file "$app/.env")
src="$app/build/api-$tag"
rm -rf "$src" && mkdir -p "$src"
tar -xzf "/tmp/sinyalio-api-$tag.tar.gz" -C "$src"
rm -f "/tmp/sinyalio-api-$tag.tar.gz"

docker build -q -t "sinyalio-api:$tag" "$src" >/dev/null
install -m 644 "$src/deploy/docker-compose.prod.yml" "$app/compose.yml"

# Migrations run on start-up and cannot be undone; keep a dump of the state before them. This script arrives
# on stdin, so nothing it starts may read stdin (docker compose exec would swallow the rest of the script).
if "${compose[@]}" ps --status running --services 2>/dev/null < /dev/null | grep -qx postgres; then
  /usr/local/sbin/sinyalio-backup < /dev/null
fi

previous="$(grep '^API_TAG=' "$app/.env" | cut -d= -f2-)"
sed -i "s/^API_TAG=.*/API_TAG=$tag/" "$app/.env"
if ! "${compose[@]}" up -d --remove-orphans --wait --wait-timeout 600 < /dev/null; then
  echo "the new API did not become healthy; its log:" >&2
  "${compose[@]}" logs --tail 80 api >&2 < /dev/null
  echo "rolling back to $previous" >&2
  sed -i "s/^API_TAG=.*/API_TAG=$previous/" "$app/.env"
  "${compose[@]}" up -d --wait --wait-timeout 600 < /dev/null || true
  exit 1
fi

# Keep the three newest builds and images for rollbacks.
ls -1dt "$app"/build/api-* | tail -n +4 | xargs -r rm -rf
docker image ls sinyalio-api --format '{{.Tag}}' | grep -vx "$tag" | grep -vx latest | tail -n +3 \
  | xargs -r -I{} docker image rm "sinyalio-api:{}" >/dev/null || true
docker image prune -f >/dev/null
echo "API $tag is up: $(curl -fsS http://127.0.0.1:8090/health); ready: $(curl -s -o /dev/null -w '%{http_code}' http://127.0.0.1:8090/health/ready)"
REMOTE
}

deploy_web() {
  local tag archive api_domain
  tag="$(revision "$WEB_REPO")"
  api_domain="$(remote "sudo grep '^API_DOMAIN=' /opt/sinyalio/.env | cut -d= -f2-")"
  [[ -n "$api_domain" ]] || { echo "API_DOMAIN is not set on the server; run deploy.sh setup first" >&2; exit 1; }
  log "Web $tag: building for https://$api_domain"
  # A variable already in the environment wins over .env.production.
  (cd "$WEB_REPO" && npm ci --no-audit --no-fund && VITE_API_BASE_URL="https://$api_domain" npm run build)

  log "Web $tag: publishing"
  archive="$(mktemp)"
  tar -C "$WEB_REPO/dist" -czf "$archive" .
  upload "$archive" "/tmp/sinyalio-web-$tag.tar.gz"
  rm -f "$archive"
  remote "sudo bash -s -- '$tag'" <<'REMOTE'
set -euo pipefail
tag="$1"
web=/var/www/sinyalio
release="$web/releases/$tag"
rm -rf "$release" && mkdir -p "$release"
tar -xzf "/tmp/sinyalio-web-$tag.tar.gz" -C "$release"
rm -f "/tmp/sinyalio-web-$tag.tar.gz"
# Tabs opened before this deploy still run an older build and lazily load its page chunks; without them the
# page fails. Keep the chunks of builds from the last 30 days next to the new ones: names carry a content hash,
# so they never clash. -p keeps the build time, so carried files still age out.
for old in "$web"/releases/*/assets; do
  [ "$old" = "$release/assets" ] && continue
  [ -d "$old" ] || continue
  find "$old" -type f -mtime -30 -exec cp -p --update=none -t "$release/assets" {} +
done
chmod -R a+rX "$release"
# Swap the symlink in one rename so no request sees a half-published release.
ln -sfn "$release" "$web/current.new" && mv -T "$web/current.new" "$web/current"
ls -1dt "$web"/releases/* | tail -n +6 | xargs -r rm -rf
echo "web $tag is live"
REMOTE
}

deploy_origin_cert() {
  local file="${1:?usage: deploy.sh origin-cert FILE}"
  grep -q 'BEGIN CERTIFICATE' "$file" || { echo "$file is not a PEM certificate" >&2; exit 1; }
  upload "$file" /tmp/sinyalio-origin.pem
  remote 'set -e
    key=/etc/ssl/sinyalio/origin.key
    # The certificate must belong to the key generated on the server.
    if [ "$(sudo openssl x509 -noout -pubkey -in /tmp/sinyalio-origin.pem | sha256sum)" != "$(sudo openssl pkey -pubout -in $key | sha256sum)" ]; then
      echo "the certificate does not match the server key (was it made from origin.csr?)" >&2; rm -f /tmp/sinyalio-origin.pem; exit 1
    fi
    sudo install -m 644 /tmp/sinyalio-origin.pem /etc/ssl/sinyalio/origin.pem
    rm -f /tmp/sinyalio-origin.pem
    sudo nginx -t && sudo systemctl reload nginx
    sudo openssl x509 -noout -subject -issuer -enddate -ext subjectAltName -in /etc/ssl/sinyalio/origin.pem'
}

deploy_status() {
  remote 'sudo docker compose -f /opt/sinyalio/compose.yml --env-file /opt/sinyalio/.env ps
    echo; echo "health: $(curl -fsS http://127.0.0.1:8090/health || echo unreachable)"
    echo "ready:  $(curl -s -o /dev/null -w "%{http_code}" http://127.0.0.1:8090/health/ready)"
    echo "web:    $(readlink /var/www/sinyalio/current)"
    echo; free -h | head -2; df -h / | tail -1'
}

case "${1:-all}" in
  setup) deploy_setup ;;
  api) deploy_api ;;
  web) deploy_web ;;
  all) deploy_api; deploy_web ;;
  origin-cert) deploy_origin_cert "${2:-}" ;;
  rotate-secrets) remote 'sudo /usr/local/sbin/sinyalio-rotate-secrets' ;;
  status) deploy_status ;;
  *) sed -n '2,17p' "$0" >&2; exit 2 ;;
esac
