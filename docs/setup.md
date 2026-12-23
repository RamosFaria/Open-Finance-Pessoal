# Setup local

## Pré-requisitos

- Git
- Para o `setup.sh`: Bash e **Python 3** (valida o `config/categories.json`)
- Para o `setup.ps1`: PowerShell 5.1+
- Para Docker: Docker Engine + Compose
- Para Aspire: **.NET 10 SDK**, **Node.js 22+** e o [Aspire CLI](https://get.aspire.dev) no `PATH`

## Primeira vez

Linux / macOS:

```bash
git clone <url-do-repositorio>
cd Open-Finance-Pessoal
chmod +x setup.sh .githooks/pre-commit
./setup.sh
```

Windows (PowerShell):

```powershell
git clone <url-do-repositorio>
cd Open-Finance-Pessoal
.\setup.ps1
```

O script:

1. Copia `.env.example` para `.env` se ainda não existir
2. Pergunta `DATA_PROVIDER` (`Fake` por padrão)
3. No modo `Pluggy`, pede `CLIENT_ID`, `CLIENT_SECRET` e `ITEM_IDS`
4. Valida o `.env` e o `config/categories.json`
5. Só então sobe Docker Compose ou Aspire, se você pedir

Para só configurar, sem subir:

```bash
./setup.sh --no-start
```

```powershell
.\setup.ps1 -NoStart
```

## Rodar depois

Docker Compose (lê o `.env` da raiz):

```bash
docker compose up --build
```

Aspire:

```bash
dotnet run --project backend/src/OpenFinance.AppHost --launch-profile http
```

- Site: http://127.0.0.1:5173
- API: http://127.0.0.1:5106/health

## Dados e categorias

- SQLite: pasta `data/` (gitignorada). `SQLITE_PATH` no `.env` substitui esse caminho se preenchido
- Regras: edite `config/categories.json` e sincronize de novo
- No Linux/macOS o setup grava `DOCKER_UID` e `DOCKER_GID` para o container gravar em `./data`

Modo demo (`Fake`) não usa credencial e grava `data/openfinance-demo.db`.
Modo real (`Pluggy`) grava `data/openfinance.db`.

Credenciais reais: [meu-pluggy.md](meu-pluggy.md).
