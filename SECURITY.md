# Segurança

Este projeto é **self-hosted e somente leitura**. Cada pessoa clona o repositório e roda na própria máquina, com as próprias credenciais da Pluggy.

## Como reportar uma vulnerabilidade

**Não abra issue pública** com exploit, credencial, itemId, extrato ou print de dados reais.

1. Use o advisory privado do GitHub, se o repositório estiver no GitHub: **Security → Advisories → New draft advisory**.
2. Se o advisory privado não estiver disponível, abra uma issue pedindo um canal privado **sem** detalhes sensíveis.
3. Descreva o impacto, o componente (API, site, Docker, setup) e o passo a passo com dados fictícios.

Não envie `CLIENT_ID`, `CLIENT_SECRET`, `apiKey`, senha de banco, CPF ou número de conta.

## O que este projeto protege

- A API escuta em `127.0.0.1` (ou só na rede interna do container, publicada em `127.0.0.1`).
- Segredos ficam no `.env` local, fora do Git.
- O SQLite fica em `data/`, fora do Git.
- Não há instância hospedada nem modo multiusuário.

## O que você precisa fazer

- Trate o `.env` como senha.
- Não publique a API na internet nem a ofereça para terceiros.
- Se uma credencial vazar, revogue/rotacione o Client Secret na Pluggy e gere outro.
- Confira periodicamente a documentação oficial da Pluggy: limites, telas e regras do plano pessoal mudam.

## Escopo

Vulnerabilidades no código deste repositório. Problemas da Pluggy, do Open Finance ou do seu banco devem ser tratados com o respectivo suporte.
