# Open Finance Pessoal

Aplicação **local, self-hosted e somente leitura** para consolidar as **suas** contas via Open Finance (Pluggy / Meu Pluggy / Passport). Cada pessoa clona o repositório e roda na própria máquina, com as **próprias** credenciais.

Não há instância hospedada, nuvem deste projeto nem modo multiusuário.

> **Aviso:** o padrão é o modo demo (`DATA_PROVIDER=Fake`), com dados fictícios. Credenciais reais ficam só no seu `.env`. Leia o [aviso legal](docs/aviso-legal.md).

---

## Prints (modo demo)

### Resumo, evolução mensal e categorias
![Resumo mensal no modo demo](docs/screenshots/resumo.png)

### Transações, filtros e exportação CSV
![Transações com filtros no modo demo](docs/screenshots/transacoes.png)

### Configurações e sincronização
![Configurações e status de sincronização no modo demo](docs/screenshots/configuracoes.png)

---

## Começar em 3 passos

1. Clone o repositório.
2. Rode o setup (`./setup.sh` ou `.\setup.ps1`).
3. Abra http://127.0.0.1:5173

O setup copia `.env.example` para `.env`, pede os valores, valida a configuração e só então sobe a aplicação.

Guia completo: [docs/setup.md](docs/setup.md).

Para usar dados reais, siga [docs/meu-pluggy.md](docs/meu-pluggy.md): criar conta no Passport, conectar o banco, obter `CLIENT_ID`, `CLIENT_SECRET` e `itemIds`, e preencher o `.env`. As telas atuais estão no [guia da API do Passport](https://passport.pluggy.ai/api-guide).

---

## Arquitetura

```mermaid
flowchart LR
    Browser["Navegador\nhttp://127.0.0.1:5173"] -->|CORS local| Web["Site React"]
    Web -->|HTTP REST| Api["API .NET\n127.0.0.1:5106"]
    Api --> Sync["SyncService"]
    Sync --> Rules["config/categories.json"]
    Sync --> Provider{"DATA_PROVIDER"}
    Provider -->|Fake| Fake["FakeProvider"]
    Provider -->|Pluggy| Pluggy["API Pluggy"]
    Api <--> Db[("SQLite em data/")]
```

```text
.
├── setup.sh / setup.ps1     # copia .env.example, pergunta valores, valida e sobe
├── .env.example             # modelo comentado (Fake por padrão)
├── config/categories.json   # regras editáveis de categorização
├── data/                    # SQLite local (gitignorado)
├── backend/                 # API .NET 10, Aspire, testes
├── web/                     # site React + Vite
├── docs/                    # guias de Pluggy, consentimento, segurança e aviso legal
└── docker-compose.yml       # API + site em 127.0.0.1, volume ./data
```

---

## Configuração (`.env`)

| Variável | Padrão | Função |
| --- | --- | --- |
| `DATA_PROVIDER` | `Fake` | `Fake` ou `Pluggy` |
| `CLIENT_ID` | vazio | Client ID da sua aplicação pessoal |
| `CLIENT_SECRET` | vazio | Client Secret (aparece uma vez na Pluggy) |
| `ITEM_IDS` | vazio | itemIds separados por vírgula |
| `PLUGGY_BASE_URL` | `https://api.pluggy.ai` | host da API da Pluggy |
| `CATEGORIES_PATH` | `config/categories.json` | regras de categoria |
| `DATA_DIR` | `data` | pasta do SQLite |
| `SQLITE_PATH` | vazio | caminho completo do arquivo SQLite; se preenchido, substitui `DATA_DIR` |
| `DOCKER_UID` / `DOCKER_GID` | vazio | UID/GID do container da API; o setup preenche no Linux/macOS |

No modo `Pluggy`, o setup recusa subir se faltar credencial ou itemId.

---

## Docker Compose ou Aspire

**Docker Compose**

```bash
./setup.sh --docker
# ou, depois do setup:
docker compose up --build
```

**Aspire**

```bash
./setup.sh --aspire
# ou:
dotnet run --project backend/src/OpenFinance.AppHost --launch-profile http
```

As duas formas leem o `.env` da raiz. Portas só em `127.0.0.1`. O Aspire 17 também precisa do [Aspire CLI](https://get.aspire.dev) no `PATH`.

---

## Consentimento

Há o consentimento do banco e, no fluxo do Dashboard com o conector MeuPluggy, uma autorização que a documentação da Pluggy descreve com **duração de 1 ano**. Quando as leituras voltam vazias, reconecte no Passport ou no Dashboard e confira se o `itemId` mudou.

Detalhes e links oficiais: [docs/consentimento.md](docs/consentimento.md).

Limites do plano pessoal (quantidade de conexões, gratuidade, uso permitido) **mudam**. Confira o Passport, o pricing e a documentação da Pluggy citados em [docs/meu-pluggy.md](docs/meu-pluggy.md).

---

## Segurança e privacidade

- Somente leitura: sem pagamento, PIX ou transferência.
- Segredos só no `.env`.
- Dados só na máquina da pessoa (`data/*.db`).
- API só em `127.0.0.1`.

Texto completo: [docs/seguranca.md](docs/seguranca.md).

---

## Aviso legal

Projeto **não oficial**, sem afiliação com a Pluggy ou qualquer banco, para uso pessoal, **sem garantias**. Cada pessoa é responsável pelas próprias credenciais e dados. **Não hospede publicamente para terceiros.**

Texto completo: [docs/aviso-legal.md](docs/aviso-legal.md).

---

## Testes

```bash
cd backend && dotnet test OpenFinance.slnx
cd ../web && npm ci && npm run build
```

O CI também roda gitleaks. Dependabot acompanha NuGet, npm, Actions e Docker.

---

## Licença e contribuição

- [MIT](LICENSE)
- [CONTRIBUTING.md](CONTRIBUTING.md)
- [SECURITY.md](SECURITY.md)

Em issues e PRs, **nunca cole** credenciais, itemIds ou dados financeiros reais.
