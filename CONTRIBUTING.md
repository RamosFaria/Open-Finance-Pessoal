# Como contribuir

Obrigado pelo interesse. Este repositório é um app **pessoal, local e self-hosted**. Não há servidor compartilhado.

## Antes de abrir issue ou PR

- **Nunca cole** `CLIENT_ID`, `CLIENT_SECRET`, itemId, `apiKey`, senha, extrato, CPF ou print com dados reais.
- Reproduza no modo `DATA_PROVIDER=Fake` sempre que possível.
- Leia [SECURITY.md](SECURITY.md) se o assunto for vulnerabilidade.

## Setup de desenvolvimento

Pré-requisitos e detalhes: [docs/setup.md](docs/setup.md).

```bash
./setup.sh --no-start
```

No Windows:

```powershell
.\setup.ps1 -NoStart
```

O setup cria o `.env` local, valida a configuração e aponta o hook de pre-commit para `.githooks`.

Para o hook com gitleaks:

```bash
# opcional, recomendado
pip install pre-commit
pre-commit install
```

Ou mantenha o hook em `.githooks/pre-commit` (o setup já configura `core.hooksPath`).

## Testes

```bash
cd backend
dotnet test OpenFinance.slnx

cd ../web
npm ci
npm run build
```

## Regras de categorização

Edite `config/categories.json`. Não coloque nomes de bancos, contas ou estabelecimentos pessoais no conjunto padrão do repositório. Cada pessoa pode personalizar o arquivo na própria cópia.

## Pull requests

- Explique o porquê da mudança.
- Inclua ou atualize testes quando o comportamento mudar.
- Não versione `.env`, `data/*.db` nem qualquer segredo.
