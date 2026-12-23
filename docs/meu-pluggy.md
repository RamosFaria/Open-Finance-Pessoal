# Conectar as suas contas (Meu Pluggy / Passport)

Este guia é para **uso pessoal**: você lê as **suas** contas, na **sua** máquina, com as **suas** credenciais.

A Pluggy altera telas, nomes e limites com frequência. Antes de começar, confira a documentação atual:

- Uso pessoal: [docs.pluggy.ai — Personal use with Meu Pluggy](https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use) ([versão em português](https://docs.pluggy.ai/pt/docs/guides/meu-pluggy-personal-use))
- Passport: [pluggy.ai/passport](https://www.pluggy.ai/passport)
- Guia das telas de API: [passport.pluggy.ai/api-guide](https://passport.pluggy.ai/api-guide)
- Dashboard, conectores e itemId: [docs.pluggy.ai — Dashboard connectors](https://docs.pluggy.ai/en/docs/guides/dashboard-connectors)
- Planos e preços: [pluggy.ai/pricing](https://www.pluggy.ai/en/pricing)

Onde verificar limites e regras do plano pessoal (podem mudar): as páginas acima, o próprio Passport/Dashboard depois do login, e o pricing oficial. Não trate números deste guia como contrato.

O endereço atual do produto é [passport.pluggy.ai](https://passport.pluggy.ai). Nesta data, [meu.pluggy.ai](https://meu.pluggy.ai) redireciona para o Passport, e o guia da API em [meu.pluggy.ai/api-guide](https://meu.pluggy.ai/api-guide) redireciona para [passport.pluggy.ai/api-guide](https://passport.pluggy.ai/api-guide). Use o link que a página oficial indicar no dia.

## Caminho atual: Pluggy Passport

Segundo a documentação vigente da Pluggy, o **Meu Pluggy passou a se chamar Pluggy Passport**. Contas antigas continuam válidas. O Passport cria a aplicação de API pessoal; **não é necessário** criar aplicação no Dashboard nem conectar o conector MeuPluggy.

1. Entre no Passport em [passport.pluggy.ai](https://passport.pluggy.ai).
2. Verifique a conta com o CPF, conectando um banco **no seu nome**, pelo Open Finance. Conclua o fluxo no site ou app do banco e volte ao Passport.
3. Conecte os demais bancos na Carteira, se quiser.
4. Abra **Acesso via API** (a documentação da Pluggy às vezes escreve **Acesso à API**). Crie um time pessoal (ou escolha um do qual você seja proprietário), selecione as conexões e clique em **Criar acesso**.
5. Copie **Client ID** e **Client Secret**. O secret aparece **uma única vez**.
6. Em **Conexões na API**, espere **Disponível na API** e copie o **itemId** de cada banco. IDs da Carteira ou de MCP não servem.
7. Cole esses valores no seu `.env` (`CLIENT_ID`, `CLIENT_SECRET`, `ITEM_IDS`).

Passo a passo com as telas atuais: [https://passport.pluggy.ai/api-guide](https://passport.pluggy.ai/api-guide).

No acesso pessoal, `GET /v2/items` devolve lista vazia. O itemId vem da tela do Passport (ou do webhook `item/updated`, se você configurar). Por isso este projeto pede `ITEM_IDS` no `.env`.

Se você conectar um banco novo depois, volte em **Acesso via API → Conexões na API** e inclua a conexão. Ela não entra sozinha. No mesmo lugar você pode alterar as conexões, gerar um novo secret ou revogar o acesso.

## Caminho legado: Dashboard + conector MeuPluggy

Use este fluxo só se a sua conta ainda estiver nele, ou se a própria Pluggy indicar isso depois do login:

1. Crie conta no Meu Pluggy / Passport e conecte os bancos.
2. Entre no [Dashboard](https://dashboard.pluggy.ai) e crie **uma** aplicação.
3. Copie **Client ID** e **Client Secret** da aplicação.
4. Na aplicação, crie uma conexão e escolha o conector **MeuPluggy** — não escolha o banco direto, nem Sandbox, nem Pluggy Bank.
5. Autorize com a conta do Meu Pluggy.
6. Na página Demo, em **Connected Items**, copie o **itemId**.

A documentação atual de uso pessoal diz que o Passport já cria a aplicação e **não exige** esse login no Dashboard.

## Limites que você deve reconferir

Na data desta documentação, o Passport cita **até 5 conexões**; o guia da API diz que o acesso é gratuito para ler os **próprios** dados, em uso pessoal; o pricing ainda chama o portal de “Meu Pluggy” e fala em **até 5 conexões ativas do mesmo titular**. Contas de outras pessoas ou produto para terceiros exigem plano pago. Isso **pode mudar**. Confira:

- [https://www.pluggy.ai/passport](https://www.pluggy.ai/passport)
- [https://passport.pluggy.ai/api-guide](https://passport.pluggy.ai/api-guide)
- [https://www.pluggy.ai/en/pricing](https://www.pluggy.ai/en/pricing)
- [https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use](https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use)

Suporte da conta pessoal: [meu-suporte@pluggy.ai](mailto:meu-suporte@pluggy.ai), a partir do e-mail da conta. Nunca envie senha de banco.

## Depois de obter as credenciais

```bash
./setup.sh
```

Escolha `DATA_PROVIDER=Pluggy`, informe `CLIENT_ID`, `CLIENT_SECRET` e `ITEM_IDS`, e suba com Docker Compose ou Aspire.

Guia de consentimento: [consentimento.md](consentimento.md).
