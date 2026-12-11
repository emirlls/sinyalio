#!/usr/bin/env bash
# Prepares the server to run Sinyalio (after bootstrap.sh). Run as root from a directory that holds the contents of
# deploy/ (deploy.sh setup uploads it and runs this). Every step is idempotent; secrets and keys that already exist
# are never replaced. Other projects on the same server are left alone.
#
#   DOMAIN (required the first time)      web client host, e.g. sinyalio.example.com.tr; kept in .env afterwards
#   API_DOMAIN                            API host; defaults to api.$DOMAIN. With a shared domain use a name one
#                                         level below it (sinyalio-api.example.com.tr) so Cloudflare's free edge
#                                         certificate (*.example.com.tr) covers it.
#   MAIL_FROM_ADDRESS                     sender of the platform's mails (first time only); defaults to
#                                         noreply@$DOMAIN. Must be on the mail provider's verified domain.
#   /opt/sinyalio/.env                    generated secrets (0600); SMTP settings are filled in by sinyalio-smtp
#   /opt/sinyalio/compose.yml             deploy/docker-compose.prod.yml
#   /opt/sinyalio/secrets/openiddict.pfx  token signing/encryption certificate (owned by the API's user)
#   /opt/sinyalio/data/blobs              report photos
#   /opt/sinyalio/data/keys               ASP.NET data-protection keys (password-reset links survive redeploys)
#   /etc/ssl/sinyalio/origin.{key,csr}    key and CSR for the Cloudflare Origin CA certificate
#   /etc/ssl/sinyalio/origin.pem          that certificate (self-signed placeholder until it is installed)
#   /var/www/sinyalio/current             the web client release nginx serves
set -euo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"   # deploy/server
DEPLOY_ROOT="$(cd "$HERE/.." && pwd)" # deploy
APP_DIR=/opt/sinyalio
WEB_DIR=/var/www/sinyalio
TLS_DIR=/etc/ssl/sinyalio
APP_UID=1654 # the unprivileged user of the .NET runtime image
HOST_PATTERN='^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$'

log() { printf '\n==> %s\n' "$*"; }
[[ $EUID -eq 0 ]] || { echo "run as root (sudo)" >&2; exit 1; }
secret() { openssl rand -hex 24; }
stored() { [[ -f "$APP_DIR/.env" ]] && grep "^$1=" "$APP_DIR/.env" | cut -d= -f2- || true; }

DOMAIN="${DOMAIN:-$(stored DOMAIN)}"
[[ "$DOMAIN" =~ $HOST_PATTERN ]] \
  || { echo "set DOMAIN to the web client's host (for example DOMAIN=sinyalio.example.com.tr)" >&2; exit 1; }
API_DOMAIN="${API_DOMAIN:-$(stored API_DOMAIN)}"
API_DOMAIN="${API_DOMAIN:-api.$DOMAIN}"
[[ "$API_DOMAIN" =~ $HOST_PATTERN && "$API_DOMAIN" != "$DOMAIN" ]] \
  || { echo "API_DOMAIN must be a host name other than DOMAIN" >&2; exit 1; }

log "Packages"
DEBIAN_FRONTEND=noninteractive apt-get -o DPkg::Lock::Timeout=600 install -y -q nginx openssl >/dev/null

log "Directories"
install -d -m 755 "$APP_DIR" "$APP_DIR/data" "$WEB_DIR" "$WEB_DIR/releases"
install -d -m 700 "$APP_DIR/secrets" "$APP_DIR/backups" "$APP_DIR/build"
install -d -m 750 -o "$APP_UID" -g "$APP_UID" "$APP_DIR/data/blobs" "$APP_DIR/data/keys"
install -m 644 "$DEPLOY_ROOT/docker-compose.prod.yml" "$APP_DIR/compose.yml"

log "Secrets ($APP_DIR/.env)"
if [[ ! -f "$APP_DIR/.env" ]]; then
  umask 077
  # Hex only: the values end up in connection strings and command lines without any quoting.
  # The admin password also has to satisfy ABP's policy (upper, lower, digit, symbol).
  cat > "$APP_DIR/.env" <<ENV
DOMAIN=$DOMAIN
API_DOMAIN=$API_DOMAIN
POSTGRES_PASSWORD=$(secret)
OPENIDDICT_CERT_PASSWORD=$(secret)
ADMIN_EMAIL=admin@$DOMAIN
ADMIN_PASSWORD=Sn-$(openssl rand -hex 10)-X9
MAIL_FROM_ADDRESS=${MAIL_FROM_ADDRESS:-noreply@$DOMAIN}
SMTP_HOST=
SMTP_PORT=587
SMTP_USERNAME=
SMTP_PASSWORD=
API_TAG=latest
ENV
  umask 022
  echo "generated; the first admin password is in ADMIN_PASSWORD"
else
  for key in DOMAIN API_DOMAIN; do
    grep -q "^$key=" "$APP_DIR/.env" || echo "$key=${!key}" >> "$APP_DIR/.env"
  done
  echo "kept the existing file"
fi
chmod 600 "$APP_DIR/.env"

log "OpenIddict certificate"
if [[ ! -f "$APP_DIR/secrets/openiddict.pfx" ]]; then
  pass="$(stored OPENIDDICT_CERT_PASSWORD)"
  work="$(mktemp -d)"
  # One certificate signs and encrypts tokens, so it needs both key usages. Valid for two years.
  openssl req -x509 -newkey rsa:3072 -sha256 -days 730 -nodes -subj "/CN=Sinyalio OpenIddict" \
    -addext "keyUsage=critical,digitalSignature,keyEncipherment" \
    -keyout "$work/key.pem" -out "$work/cert.pem" 2>/dev/null
  CERT_PASS="$pass" openssl pkcs12 -export -inkey "$work/key.pem" -in "$work/cert.pem" \
    -out "$APP_DIR/secrets/openiddict.pfx" -passout env:CERT_PASS
  rm -rf "$work"
  echo "created; expires $(date -d '+730 days' +%F)"
fi
chown "$APP_UID:$APP_UID" "$APP_DIR/secrets/openiddict.pfx"
chmod 400 "$APP_DIR/secrets/openiddict.pfx"

log "Origin TLS key and certificate request ($DOMAIN, $API_DOMAIN)"
install -d -m 755 "$TLS_DIR"
if [[ ! -f "$TLS_DIR/origin.key" ]]; then
  openssl req -new -newkey rsa:2048 -nodes -subj "/CN=$DOMAIN" \
    -addext "subjectAltName=DNS:$DOMAIN,DNS:$API_DOMAIN" \
    -keyout "$TLS_DIR/origin.key" -out "$TLS_DIR/origin.csr" 2>/dev/null
fi
chmod 600 "$TLS_DIR/origin.key"
if [[ ! -f "$TLS_DIR/origin.pem" ]]; then
  # Lets nginx start before the Cloudflare certificate is installed (deploy.sh origin-cert).
  openssl x509 -req -days 30 -in "$TLS_DIR/origin.csr" -signkey "$TLS_DIR/origin.key" \
    -copy_extensions copy -out "$TLS_DIR/origin.pem" 2>/dev/null
  echo "placeholder certificate in place; install the Cloudflare Origin CA certificate for this CSR:"
  cat "$TLS_DIR/origin.csr"
fi

log "Web client directory"
if [[ ! -e "$WEB_DIR/current" ]]; then
  install -d -m 755 "$WEB_DIR/releases/initial"
  echo '<!doctype html><title>Sinyalio</title><p>Sinyalio is being deployed.</p>' > "$WEB_DIR/releases/initial/index.html"
  ln -sfn "$WEB_DIR/releases/initial" "$WEB_DIR/current"
fi

log "Helper scripts"
install -m 755 "$HERE/cloudflare-sync.sh" /usr/local/sbin/sinyalio-cloudflare-sync
install -m 755 "$HERE/backup.sh" /usr/local/sbin/sinyalio-backup
install -m 755 "$HERE/bootstrap.sh" /usr/local/sbin/sinyalio-bootstrap
install -m 755 "$HERE/rotate-secrets.sh" /usr/local/sbin/sinyalio-rotate-secrets
install -m 755 "$HERE/smtp-setup.sh" /usr/local/sbin/sinyalio-smtp
cat > /etc/cron.d/sinyalio <<'CRON'
# Daily database and photo backup; weekly refresh of Cloudflare's address ranges (firewall + real client IP).
SHELL=/bin/bash
PATH=/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin
45 3 * * * root /usr/local/sbin/sinyalio-backup >> /var/log/sinyalio-backup.log 2>&1
27 5 * * 1 root /usr/local/sbin/sinyalio-cloudflare-sync >> /var/log/sinyalio-cloudflare-sync.log 2>&1
CRON
chmod 644 /etc/cron.d/sinyalio

log "nginx ($DOMAIN, $API_DOMAIN)"
render() { sed -e "s/__API_DOMAIN__/$API_DOMAIN/g" -e "s/__DOMAIN__/$DOMAIN/g" "$1" > "$2"; chmod 644 "$2"; }
render "$HERE/nginx/sinyalio.conf" /etc/nginx/sites-available/sinyalio.conf
render "$HERE/nginx/sinyalio-tls.conf" /etc/nginx/snippets/sinyalio-tls.conf
render "$HERE/nginx/sinyalio-web-headers.conf" /etc/nginx/snippets/sinyalio-web-headers.conf
render "$HERE/nginx/sinyalio-api-headers.conf" /etc/nginx/snippets/sinyalio-api-headers.conf
render "$HERE/nginx/sinyalio-proxy.conf" /etc/nginx/snippets/sinyalio-proxy.conf
ln -sfn /etc/nginx/sites-available/sinyalio.conf /etc/nginx/sites-enabled/sinyalio.conf
rm -f /etc/nginx/sites-enabled/default
# One catch-all for the whole server: only when no other site already declares a default server.
has_default=false
for site in /etc/nginx/sites-enabled/*; do
  [[ -e "$site" && "$site" != */00-reject-unknown.conf ]] || continue
  grep -qs 'default_server' "$site" && has_default=true
done
if [[ $has_default == false ]]; then
  render "$HERE/nginx/00-reject-unknown.conf" /etc/nginx/sites-available/00-reject-unknown.conf
  ln -sfn /etc/nginx/sites-available/00-reject-unknown.conf /etc/nginx/sites-enabled/00-reject-unknown.conf
fi
sed -i 's/^\s*#\s*server_tokens off;/\tserver_tokens off;/' /etc/nginx/nginx.conf

log "Cloudflare ranges: firewall and real client IP"
/usr/local/sbin/sinyalio-cloudflare-sync

nginx -t
systemctl enable --now nginx >/dev/null
systemctl reload nginx

log "Done"
echo "Next: deploy.sh api, then deploy.sh web. E-mail: sudo sinyalio-smtp (interactive)."
