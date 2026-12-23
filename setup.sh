#!/usr/bin/env bash
# Configura o Open Finance Pessoal para uso local self-hosted.
# Copia .env.example -> .env, pede os valores, valida e só então sobe a aplicação.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$ROOT"

START_MODE="ask"   # ask | docker | aspire | none
NON_INTERACTIVE=0

usage() {
  cat <<'EOF'
Uso: ./setup.sh [--docker | --aspire | --no-start] [--non-interactive]

  --docker            Depois de validar, sobe com Docker Compose
  --aspire            Depois de validar, sobe com .NET Aspire
  --no-start          Só configura e valida; não sobe a aplicação
  --non-interactive   Não pergunta nada; usa o .env já preenchido
EOF
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --docker) START_MODE="docker" ;;
    --aspire) START_MODE="aspire" ;;
    --no-start) START_MODE="none" ;;
    --non-interactive) NON_INTERACTIVE=1 ;;
    -h|--help) usage; exit 0 ;;
    *) echo "Opção desconhecida: $1" >&2; usage; exit 1 ;;
  esac
  shift
done

need_cmd() {
  command -v "$1" >/dev/null 2>&1
}

prompt() {
  local label="$1"
  local default="${2:-}"
  local value=""
  if [[ "$NON_INTERACTIVE" -eq 1 ]]; then
    printf '%s' "$default"
    return
  fi
  if [[ -n "$default" ]]; then
    read -r -p "$label [$default]: " value || true
    printf '%s' "${value:-$default}"
  else
    read -r -p "$label: " value || true
    printf '%s' "$value"
  fi
}

prompt_secret() {
  local label="$1"
  local value=""
  if [[ "$NON_INTERACTIVE" -eq 1 ]]; then
    printf '%s' ""
    return
  fi
  read -r -s -p "$label: " value || true
  echo >&2
  printf '%s' "$value"
}

upsert_env() {
  local key="$1"
  local value="$2"
  local file="$ROOT/.env"
  local tmp
  tmp="$(mktemp)"
  if grep -qE "^${key}=" "$file"; then
    awk -v k="$key" -v v="$value" '
      BEGIN { done=0 }
      $0 ~ "^" k "=" { print k "=" v; done=1; next }
      { print }
      END { if (!done) print k "=" v }
    ' "$file" > "$tmp"
  else
    cat "$file" > "$tmp"
    printf '%s=%s\n' "$key" "$value" >> "$tmp"
  fi
  mv "$tmp" "$file"
}

read_env() {
  local key="$1"
  local line
  line="$(grep -E "^${key}=" "$ROOT/.env" | tail -n 1 || true)"
  printf '%s' "${line#*=}"
}

echo "Open Finance Pessoal — setup local (self-hosted)"
echo "Os segredos ficam só no .env desta máquina. Nada é enviado para um servidor deste projeto."
echo

if [[ ! -f "$ROOT/.env.example" ]]; then
  echo "Não encontrei .env.example na raiz do repositório." >&2
  exit 1
fi

if [[ ! -f "$ROOT/.env" ]]; then
  cp "$ROOT/.env.example" "$ROOT/.env"
  echo "Criei .env a partir de .env.example."
else
  echo ".env já existe; vou atualizar só os valores que você informar."
fi

mkdir -p "$ROOT/data"
if command -v id >/dev/null 2>&1; then
  upsert_env DOCKER_UID "$(id -u)"
  upsert_env DOCKER_GID "$(id -g)"
fi
if [[ ! -f "$ROOT/config/categories.json" ]]; then
  echo "Arquivo config/categories.json não encontrado." >&2
  exit 1
fi

if [[ -d "$ROOT/.git" ]]; then
  git -C "$ROOT" config core.hooksPath .githooks >/dev/null 2>&1 || true
  echo "Hook de pre-commit apontado para .githooks (detecção de segredos)."
fi

provider="$(read_env DATA_PROVIDER)"
provider="${provider:-Fake}"

if [[ "$NON_INTERACTIVE" -eq 0 ]]; then
  provider="$(prompt "DATA_PROVIDER (Fake|Pluggy)" "$provider")"
fi

provider="$(printf '%s' "$provider" | awk '{print tolower($0)}')"
case "$provider" in
  fake) provider="Fake" ;;
  pluggy) provider="Pluggy" ;;
  *)
    echo "DATA_PROVIDER inválido: use Fake ou Pluggy." >&2
    exit 1
    ;;
esac
upsert_env DATA_PROVIDER "$provider"

if [[ "$provider" == "Pluggy" ]]; then
  current_id="$(read_env CLIENT_ID)"
  current_secret="$(read_env CLIENT_SECRET)"
  current_items="$(read_env ITEM_IDS)"

  if [[ "$NON_INTERACTIVE" -eq 0 ]]; then
    entered_id="$(prompt "CLIENT_ID" "$current_id")"
    if [[ -n "$current_secret" ]]; then
      echo "CLIENT_SECRET já está preenchido no .env. Pressione Enter para manter."
    fi
    entered_secret="$(prompt_secret "CLIENT_SECRET")"
    entered_items="$(prompt "ITEM_IDS (separados por vírgula)" "$current_items")"
    [[ -n "$entered_id" ]] && upsert_env CLIENT_ID "$entered_id"
    [[ -n "$entered_secret" ]] && upsert_env CLIENT_SECRET "$entered_secret"
    [[ -n "$entered_items" ]] && upsert_env ITEM_IDS "$entered_items"
  fi
fi

upsert_env CATEGORIES_PATH "config/categories.json"
upsert_env DATA_DIR "data"

echo
echo "Validando configuração..."

fail=0
provider="$(read_env DATA_PROVIDER)"
if [[ "$provider" != "Fake" && "$provider" != "Pluggy" ]]; then
  echo "- DATA_PROVIDER deve ser Fake ou Pluggy." >&2
  fail=1
fi

if [[ "$provider" == "Pluggy" ]]; then
  [[ -n "$(read_env CLIENT_ID)" ]] || { echo "- CLIENT_ID é obrigatório no modo Pluggy." >&2; fail=1; }
  [[ -n "$(read_env CLIENT_SECRET)" ]] || { echo "- CLIENT_SECRET é obrigatório no modo Pluggy." >&2; fail=1; }
  [[ -n "$(read_env ITEM_IDS)" ]] || { echo "- ITEM_IDS é obrigatório no modo Pluggy." >&2; fail=1; }
fi

if ! python3 - "$ROOT/config/categories.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path, encoding="utf-8") as fh:
    data = json.load(fh)
if not isinstance(data.get("rules"), list) or not data["rules"]:
    raise SystemExit("categories.json precisa de uma lista 'rules' não vazia.")
for rule in data["rules"]:
    if not rule.get("category") or not rule.get("keywords"):
        raise SystemExit("cada regra precisa de category e keywords.")
print("categories.json ok")
PY
then
  echo "- config/categories.json inválido." >&2
  fail=1
fi

if grep -E '^(CLIENT_SECRET|CLIENT_ID)=.+' "$ROOT/.env.example" >/dev/null; then
  echo "- .env.example não pode conter credenciais reais." >&2
  fail=1
fi

if [[ "$fail" -ne 0 ]]; then
  echo "Configuração inválida. Corrija o .env e rode o setup de novo." >&2
  exit 1
fi

echo "Configuração válida. DATA_PROVIDER=$provider"
echo "SQLite local: $ROOT/data"
echo

if [[ "$START_MODE" == "none" ]]; then
  echo "Nada foi iniciado (--no-start). Quando quiser:"
  echo "  docker compose up --build"
  echo "  ou: dotnet run --project backend/src/OpenFinance.AppHost --launch-profile http"
  exit 0
fi

if [[ "$START_MODE" == "ask" && "$NON_INTERACTIVE" -eq 0 ]]; then
  echo "Como deseja subir?"
  echo "  1) Docker Compose"
  echo "  2) .NET Aspire"
  echo "  3) Não subir agora"
  choice="$(prompt "Escolha" "1")"
  case "$choice" in
    1) START_MODE="docker" ;;
    2) START_MODE="aspire" ;;
    *) START_MODE="none" ;;
  esac
elif [[ "$START_MODE" == "ask" ]]; then
  START_MODE="none"
fi

case "$START_MODE" in
  docker)
    need_cmd docker || { echo "Docker não encontrado." >&2; exit 1; }
    echo "Subindo com Docker Compose em 127.0.0.1 ..."
    docker compose up --build
    ;;
  aspire)
    need_cmd dotnet || { echo ".NET SDK não encontrado." >&2; exit 1; }
    echo "Subindo com .NET Aspire..."
    dotnet run --project "$ROOT/backend/src/OpenFinance.AppHost" --launch-profile http
    ;;
  none)
    echo "Configuração pronta. Site: http://127.0.0.1:5173"
    ;;
esac
