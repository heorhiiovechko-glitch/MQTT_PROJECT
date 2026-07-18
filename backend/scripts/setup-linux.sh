#!/usr/bin/env bash
# WindOps Linux setup — EMQX + TimescaleDB + Node backend + React dashboard
# Usage: ./backend/scripts/setup-linux.sh [--all | --docker | --backend | --dashboard | --emqx-auth]
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
BACKEND_DIR="$REPO_ROOT/backend"
DASHBOARD_DIR="$REPO_ROOT/windflow-vision-main"
CERTS_DIR="$REPO_ROOT/deploy/linux/certs"

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

log()  { echo -e "${GREEN}[setup]${NC} $*"; }
warn() { echo -e "${YELLOW}[warn]${NC} $*"; }
err()  { echo -e "${RED}[error]${NC} $*" >&2; }

run_docker=false
run_backend=false
run_dashboard=false
run_emqx_auth=false

if [[ $# -eq 0 ]]; then
  run_docker=true
  run_backend=true
  run_dashboard=true
fi

for arg in "$@"; do
  case "$arg" in
    --all)        run_docker=true; run_backend=true; run_dashboard=true ;;
    --docker)     run_docker=true ;;
    --backend)    run_backend=true ;;
    --dashboard)  run_dashboard=true ;;
    --emqx-auth)  run_emqx_auth=true ;;
    -h|--help)
      echo "Usage: $0 [--all | --docker | --backend | --dashboard | --emqx-auth]"
      exit 0
      ;;
    *) err "Unknown option: $arg"; exit 1 ;;
  esac
done

# ---------------------------------------------------------------------------
# Prerequisites
# ---------------------------------------------------------------------------
check_prereqs() {
  log "Checking prerequisites..."

  if ! command -v node &>/dev/null; then
    err "Node.js not found. Install Node 20 LTS:"
    err "  curl -fsSL https://deb.nodesource.com/setup_20.x | sudo -E bash -"
    err "  sudo apt install -y nodejs"
    exit 1
  fi

  local node_major
  node_major=$(node -v | cut -d. -f1 | tr -d v)
  if [[ "$node_major" -lt 18 ]]; then
    warn "Node.js $(node -v) detected. Node 20 LTS recommended."
  fi

  if $run_docker && ! command -v docker &>/dev/null; then
    err "Docker not found. Install: curl -fsSL https://get.docker.com | sudo sh"
    exit 1
  fi
}

# ---------------------------------------------------------------------------
# TLS certs for EMQX
# ---------------------------------------------------------------------------
ensure_certs() {
  if [[ -f "$CERTS_DIR/cert.pem" && -f "$CERTS_DIR/key.pem" ]]; then
    log "TLS certs already exist at $CERTS_DIR"
    return
  fi

  log "Generating self-signed TLS certs for EMQX (pilot)..."
  mkdir -p "$CERTS_DIR"
  openssl req -x509 -newkey rsa:4096 \
    -keyout "$CERTS_DIR/key.pem" \
    -out "$CERTS_DIR/cert.pem" \
    -days 3650 -nodes \
    -subj "/CN=windops-mqtt/O=WindOps/C=IN"
  cp "$CERTS_DIR/cert.pem" "$CERTS_DIR/cacert.pem"
  chmod 755 "$CERTS_DIR"
  chmod 644 "$CERTS_DIR/cert.pem" "$CERTS_DIR/cacert.pem" "$CERTS_DIR/key.pem"
  log "Certs written to $CERTS_DIR"
  warn "Replace with CA-signed cert before full fleet rollout."
}

# ---------------------------------------------------------------------------
# Docker: EMQX + TimescaleDB
# ---------------------------------------------------------------------------
setup_docker() {
  ensure_certs

  log "Starting EMQX + TimescaleDB via docker compose..."
  cd "$BACKEND_DIR"

  if ! grep -q "deploy/linux/certs" docker-compose.yml 2>/dev/null; then
    warn "Add cert volume mount to docker-compose.yml emqx service:"
    warn "  - ../deploy/linux/certs:/opt/emqx/etc/certs:ro"
  fi

  docker compose up -d

  log "Waiting for TimescaleDB to be healthy..."
  local retries=30
  while [[ $retries -gt 0 ]]; do
    if docker exec windops-timescaledb pg_isready -U windops -d windops &>/dev/null; then
      log "TimescaleDB is ready."
      break
    fi
    retries=$((retries - 1))
    sleep 2
  done

  if [[ $retries -eq 0 ]]; then
    err "TimescaleDB did not become healthy in time."
    exit 1
  fi

  log "Waiting for EMQX to start..."
  retries=30
  while [[ $retries -gt 0 ]]; do
    if docker exec windops-emqx emqx ctl status &>/dev/null 2>&1; then
      log "EMQX is running."
      break
    fi
    retries=$((retries - 1))
    sleep 2
  done

  docker compose ps
}

# ---------------------------------------------------------------------------
# Backend
# ---------------------------------------------------------------------------
setup_backend() {
  log "Setting up backend..."
  cd "$BACKEND_DIR"

  if [[ ! -f .env ]]; then
    cp .env.example .env
    warn "Created backend/.env from .env.example."
  fi

  # Always use PostgreSQL on Linux Docker deploy (fix uploaded Windows .env too)
  sed -i 's|^DATABASE_URL=.*|DATABASE_URL=postgresql://windops:windops_secret@127.0.0.1:5432/windops|' .env
  sed -i '/^SQL_ROOT_URL=/d' .env
  sed -i '/^SCADA_CUSTOMER_DB=/d' .env
  if grep -q '^COMMAND_MODE=' .env; then
    sed -i 's|^COMMAND_MODE=.*|COMMAND_MODE=mqtt|' .env
  else
    echo 'COMMAND_MODE=mqtt' >> .env
  fi
  if ! grep -q '^EMQX_API_URL=' .env; then
    cat >> .env <<'EOF'
EMQX_API_URL=http://127.0.0.1:18083
EMQX_ADMIN_USER=admin
EMQX_ADMIN_PASS="WindOps#Admin2026"
EOF
  fi
  if command -v dos2unix &>/dev/null; then
    dos2unix .env 2>/dev/null || true
  else
    sed -i 's/\r$//' .env
  fi
  warn "DATABASE_URL set to PostgreSQL. Edit backend/.env for production passwords."

  mkdir -p logs data

  log "npm install..."
  npm install

  log "Running database migration..."
  npm run migrate

  log "Building TypeScript..."
  npm run build

  log "Backend ready. Start with: cd backend && npm start"
  log "Or enable systemd: sudo systemctl enable --now windops-backend"
}

# ---------------------------------------------------------------------------
# Dashboard
# ---------------------------------------------------------------------------
setup_dashboard() {
  log "Setting up dashboard..."
  cd "$DASHBOARD_DIR"

  if [[ ! -f .env ]]; then
    cp .env.example .env
    local server_ip
    server_ip=$(hostname -I 2>/dev/null | awk '{print $1}' || echo "127.0.0.1")
    sed -i "s|^VITE_WINDOPS_API_URL=.*|VITE_WINDOPS_API_URL=http://${server_ip}:3001|" .env
    warn "Created windflow-vision-main/.env with API URL http://${server_ip}:3001"
  fi

  log "npm install..."
  npm install

  log "Building dashboard..."
  npm run build

  log "Dashboard ready. Preview with:"
  log "  cd windflow-vision-main && npm run preview -- --port 4173 --host 0.0.0.0"
}

# ---------------------------------------------------------------------------
# EMQX auth
# ---------------------------------------------------------------------------
setup_emqx_auth() {
  log "Configuring EMQX authentication..."
  cd "$BACKEND_DIR"

  if [[ -f .env ]]; then
    set -a
    # shellcheck disable=SC1091
    source .env
    set +a
  fi

  export EMQX_API_URL="${EMQX_API_URL:-http://127.0.0.1:18083}"
  export EMQX_ADMIN_USER="${EMQX_ADMIN_USER:-windopsadmin}"
  export EMQX_ADMIN_PASS="${EMQX_ADMIN_PASS:-WindOps#Admin2026}"
  export MQTT_INGEST_PASSWORD="${MQTT_PASSWORD:-WindOps_Ingest_2026!}"

  warn "Using EMQX admin: $EMQX_ADMIN_USER"
  warn "If login fails, change default EMQX admin password via http://127.0.0.1:18083 first."

  node scripts/setup-emqx-auth.mjs
}

# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------
main() {
  log "WindOps Linux setup"
  log "Repo root: $REPO_ROOT"

  check_prereqs

  if $run_docker; then
    setup_docker
  fi

  if $run_backend; then
    setup_backend
  fi

  if $run_dashboard; then
    setup_dashboard
  fi

  if $run_emqx_auth; then
    setup_emqx_auth
  fi

  echo ""
  log "=== Setup complete ==="
  log "Next steps:"
  log "  1. Edit backend/.env — set strong passwords"
  log "  2. Start backend:  cd backend && npm start"
  log "  3. Start dashboard: cd windflow-vision-main && npm run preview -- --port 4173 --host 0.0.0.0"
  log "  4. Configure EMQX auth: ./backend/scripts/setup-linux.sh --emqx-auth"
  log "  5. Install systemd: sudo cp deploy/linux/systemd/*.service /etc/systemd/system/ && sudo systemctl daemon-reload"
  log "  6. Configure firewall: sudo ufw allow 8883,3001,4173/tcp"
  log "  7. Test: curl http://127.0.0.1:3001/health"
  log ""
  log "Full guide: docs/LINUX_DEPLOYMENT_RUNBOOK.md"
}

main "$@"
