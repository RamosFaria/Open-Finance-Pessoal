# Open Finance Pessoal

Aplicação local e **somente leitura** para consolidar contas bancárias, faturas de cartão de crédito e transações via **Open Finance (Pluggy — Meu Pluggy)**, com categorização configurável, resumo mensal por categoria, observabilidade com **.NET Aspire + OpenTelemetry** e **modo demo offline** para execução sem credenciais.

> **Aviso:** este projeto roda exclusivamente no seu computador (`127.0.0.1`), não realiza pagamentos nem transferências e vem com um provedor de dados fictícios (`FakeProvider`) habilitado por padrão quando não há credenciais configuradas.

---

## Prints (modo demo)

### Resumo mensal e gráfico por categoria
![Resumo mensal no modo demo](docs/screenshots/resumo.png)

### Lista de transações com filtros
![Transações com filtros no modo demo](docs/screenshots/transacoes.png)

### Configurações e sincronização
![Configurações e status de sincronização no modo demo](docs/screenshots/configuracoes.png)

---

## Arquitetura

```mermaid
flowchart LR
    Browser["Navegador\nhttp://127.0.0.1:5173"] -->|CORS restrito a 127.0.0.1:5173| Web["Site React\n(Vite + TypeScript)"]
    Web -->|HTTP REST| Api["OpenFinance.Api\nASP.NET Core Minimal API (.NET 10)\n127.0.0.1:5106"]
    Api --> Sync["SyncService\n(Upsert idempotente + Categorização)"]
    Sync --> Rules["categories.json\n(regras por palavra-chave)"]
    Sync --> Provider{"IBankDataProvider"}
    Provider -->|DataProvider=Fake\npadrão sem credenciais| Fake["FakeProvider\n(seed determinística)"]
    Provider -->|DataProvider=Pluggy| Pluggy["PluggyProvider\n(PluggyAuthHandler + /v2/transactions)"]
    Pluggy -->|HTTPS| PluggyApi["API Pluggy\n(Meu Pluggy)"]
    Api <--> Db[("SQLite\nEF Core + Migrations")]
    Api -.->|OTLP: logs, traces, métricas| Aspire["Aspire Dashboard\nhttp://127.0.0.1:15888"]
```

### Estrutura de pastas

```text
.
├── backend/
│   ├── OpenFinance.slnx
│   ├── Dockerfile                     # Build multi-stage (.NET 10, usuário não-root)
│   ├── src/
│   │   ├── OpenFinance.Api/           # Minimal API, EF Core SQLite, Providers, Categorização
│   │   ├── OpenFinance.ServiceDefaults/ # OpenTelemetry (OTLP), Health Checks, Resilience
│   │   └── OpenFinance.AppHost/       # Orquestração .NET Aspire 17 (API + Vite)
│   └── tests/
│       └── OpenFinance.Api.Tests/     # Testes unitários e de integração HTTP (xUnit)
├── web/                               # Site React + Vite + TypeScript + Dockerfile Nginx não-root
├── docs/screenshots/                  # Prints do modo demo
├── docker-compose.yml                 # Sobe API + site em modo demo (portas só em 127.0.0.1)
├── start.ps1                          # Script PowerShell local (backend + site juntos)
├── .env.example                       # Modelo de variáveis (sem valores reais)
└── .github/workflows/ci.yml           # CI: build/test .NET, build Vite e build das imagens Docker
```

---

## Como rodar

O projeto funciona **sem nenhuma credencial** no modo demo (`DataProvider=Fake`), populando automaticamente um banco SQLite separado (`openfinance-demo.db`) com 3 meses de dados fictícios realistas.

### Opção 1: .NET Aspire (recomendado para desenvolvimento e observabilidade)

Pré-requisitos: **.NET 10 SDK** e **Node.js 22+**.

```powershell
cd backend
dotnet run --project src/OpenFinance.AppHost --launch-profile http
```

- **Site:** `http://127.0.0.1:5173`
- **API:** `http://127.0.0.1:5106`
- **Dashboard do Aspire (logs, traces e métricas OpenTelemetry):** link impresso no terminal (`http://127.0.0.1:15888/login?t=...`)

### Opção 2: Docker Compose (um único comando, modo demo)

Pré-requisito: **Docker**.

```powershell
docker compose up --build
```

- **Site:** `http://127.0.0.1:5173`
- **API:** `http://127.0.0.1:5106/health`

Para encerrar: `docker compose down` (ou `docker compose down -v` para limpar o volume do banco).

### Opção 3: Script local sem Aspire nem Docker (Windows PowerShell)

```powershell
# Modo demo (força Fake mesmo se houver user-secrets no PC)
.\start.ps1 -Provider Fake

# Modo automático (usa Pluggy se houver credenciais configuradas, ou Fake)
.\start.ps1
```

---

## Rodando com credenciais reais da Pluggy (Meu Pluggy)

Nunca coloque credenciais no repositório. Use `dotnet user-secrets` ou variáveis de ambiente externas.

### Via Aspire (`AppHost`)

```powershell
cd backend/src/OpenFinance.AppHost
dotnet user-secrets set "Parameters:pluggy-client-id" "<seu clientId>"
dotnet user-secrets set "Parameters:pluggy-client-secret" "<seu clientSecret>"
dotnet user-secrets set "Pluggy:ItemIds:0" "<seu itemId>"

cd ../..
$env:DataProvider = "Pluggy"
dotnet run --project backend/src/OpenFinance.AppHost --launch-profile http
```

### Via Docker Compose (arquivo `.env` fora do repositório)

Crie um arquivo fora da pasta do projeto (ex.: `C:\Users\<voce>\.secrets\openfinance.env`):

```env
DataProvider=Pluggy
Pluggy__ClientId=<seu clientId>
Pluggy__ClientSecret=<seu clientSecret>
Pluggy__ItemIds__0=<seu itemId>
```

E suba apontando para esse arquivo:

```powershell
docker compose --env-file "C:\Users\<voce>\.secrets\openfinance.env" up --build
```

---

## Testes

```powershell
# Backend: testes unitários + testes de integração HTTP (xUnit)
cd backend
dotnet test OpenFinance.slnx

# Front-end: checagem de tipos TypeScript + build de produção
cd web
npm ci
npm run build
```

---

## Decisões técnicas

- **Valores monetários em centavos (`long`) no SQLite:** o SQLite armazena `decimal` como texto, o que impede ordenação/soma numérica confiável. A classe `Money` converte com `MidpointRounding.AwayFromZero` na borda do banco e expõe reais (`decimal`) nos DTOs da API.
- **Abstração `IBankDataProvider`:** separa a sincronização da origem dos dados. `PluggyProvider` fala com a API da Pluggy (`POST /auth` com renovação automática via `DelegatingHandler`, `GET /accounts` paginado e `GET /v2/transactions` com paginação por cursor); `FakeProvider` gera dados determinísticos por seed sem depender de rede.
- **Sincronização idempotente e aviso de consentimento:** cada transação usa o ID da Pluggy como chave primária (re-sincronizar atualiza sem duplicar). No plano Meu Pluggy o consentimento dura 1 ano — se as leituras vierem vazias ou com `USER_AUTHORIZATION_EXPIRED` / `LOGIN_ERROR`, a resposta sinaliza `consentExpired` e `consentWarning`.
- **Categorização configurável (`categories.json`):** como a categoria da Pluggy pode vir vazia, o backend aplica regras por palavras-chave com normalização de acentos e caixa. Transferências entre contas próprias e pagamentos de fatura são marcados com `excludeFromTotals: true` para evitar dupla contagem no resumo mensal.
- **Bancos separados para demo e real:** `openfinance-demo.db` no modo `Fake` e `openfinance.db` no modo `Pluggy`, evitando misturar dados fictícios com dados reais.
- **Observabilidade com Aspire 17 + OpenTelemetry:** `OpenFinance.ServiceDefaults` configura logs estruturados, traces (ASP.NET Core e HttpClient) e métricas (runtime e HTTP) exportados via OTLP para o dashboard do Aspire.

---

## Segurança

- **Somente leitura:** nenhum endpoint realiza pagamentos, PIX ou transferências.
- **Acesso estritamente local:** fora de container a API escuta apenas em `127.0.0.1:5106`; no `docker-compose.yml` as portas são publicadas exclusivamente em `127.0.0.1` no host; o CORS libera apenas a origem local do site (`http://127.0.0.1:5173` e `http://localhost:5173`).
- **Segredos fora do código e do Git:** `CLIENT_ID` e `CLIENT_SECRET` ficam em `user-secrets` ou variáveis de ambiente externas. `.gitignore` e `.dockerignore` bloqueiam `.env`, `*.db` e arquivos locais.
- **Sem dados financeiros em logs ou `localStorage`:** a API não registra valores, descrições, tokens nem corpos de erro da Pluggy; o site mantém os dados apenas em memória do React.
- **Containers não-root:** tanto `backend/Dockerfile` (`USER $APP_UID`) quanto `web/Dockerfile` (`nginxinc/nginx-unprivileged`, `USER 101`) executam sem privilégios de root.
