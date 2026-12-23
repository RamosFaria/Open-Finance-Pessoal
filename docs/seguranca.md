# Segurança e privacidade

## Somente leitura

A API deste projeto só **lê** itens, contas e transações. Não há endpoint de pagamento, PIX, transferência ou iniciação de pagamento.

## Segredos só no `.env`

- `CLIENT_ID`, `CLIENT_SECRET` e `ITEM_IDS` ficam no `.env` da sua máquina.
- `.env.example` é só o modelo, sem valores reais.
- `.gitignore`, `.dockerignore`, o hook de pre-commit e o job gitleaks no CI existem para impedir que segredo entre no Git ou na imagem Docker.
- Não use `user-secrets` como caminho principal: o modelo self-hosted é o `.env`.

## Dados só na sua máquina

- O SQLite fica em `data/` (ou no bind mount `./data` do Docker Compose).
- `DOCKER_UID` / `DOCKER_GID` só ajustam a permissão desse volume local; não são credenciais.
- Cada pessoa que clona o repositório gera o próprio banco.
- Nada neste projeto envia o seu extrato para um servidor dos autores.

## API só em 127.0.0.1

- Fora de container, a API escuta em `127.0.0.1:5106`.
- No Docker Compose, as portas são publicadas só em `127.0.0.1`.
- O CORS aceita apenas `http://127.0.0.1:5173` e `http://localhost:5173`.

## O que você não deve fazer

- Hospedar esta API na internet ou numa VPS aberta.
- Compartilhar o `.env` ou o arquivo `.db`.
- Colar credenciais ou extratos em issue, PR, chat ou print público.

Veja também [SECURITY.md](../SECURITY.md) e [aviso-legal.md](aviso-legal.md).
