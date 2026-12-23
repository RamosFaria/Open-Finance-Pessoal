# Consentimento e renovação

Há **duas camadas** diferentes. As regras oficiais mudam; confira sempre:

- [Consents and expiration](https://docs.pluggy.ai/en/docs/connections/consents)
- [Personal use with Meu Pluggy](https://docs.pluggy.ai/en/docs/guides/meu-pluggy-personal-use)
- [Guia da API do Passport](https://passport.pluggy.ai/api-guide)

## 1. Consentimento no banco (Open Finance)

Quando você conecta um banco, autoriza o compartilhamento no app ou site da instituição. Esse consentimento:

- pode ser revogado por você no banco;
- tem prazo definido no próprio consentimento (`expiresAt` / `consentExpiresAt`);
- **não tem mais um teto único de 12 meses para todos os casos**. A documentação atual da Pluggy diz que, por padrão, o consentimento Open Finance pode vir **sem data de expiração** (`null`), e alguns conectores usam prazo próprio.

Não assuma um prazo fixo no código. A API deste projeto lê `consentExpiresAt` de cada item.

Para renovar o consentimento do banco: reconecte a instituição na Carteira do Passport / Meu Pluggy e sincronize de novo neste app. Se a conexão for nova, inclua-a também em **Acesso via API → Conexões na API**.

## 2. Autorização do conector MeuPluggy no Dashboard (1 ano)

A documentação da Pluggy descreve uma autorização **separada** quando uma **aplicação do Dashboard** lê as conexões pelo conector MeuPluggy. Essa autorização **dura 1 ano** a partir do momento em que você a concede. Ela fica acima dos consentimentos de cada banco.

Quando essa autorização expira:

- as leituras voltam vazias;
- o item passa a `LOGIN_ERROR` / `USER_AUTHORIZATION_EXPIRED`;
- este app marca o consentimento como expirado na tela de Configurações.

Como renovar, segundo a documentação desse fluxo:

1. No Dashboard, abra **Aplicações → sua aplicação → Demo**.
2. Clique em **Connect Account** / **Conectar Conta**.
3. Escolha **MeuPluggy** e entre de novo com a sua conta.
4. Um novo período de 1 ano começa.

Uma sincronização automática ou um update pela API **não** renova essa autorização: ninguém está lá para fazer login. A documentação de consentimentos da Pluggy trata itens Meu Pluggy como exceção: autorização expirada não se renova com update; a pessoa repete o fluxo de conexão.

A documentação atual de uso pessoal descreve o prazo de 1 ano **para aplicação do Dashboard com o conector MeuPluggy**. Para o acesso criado direto no Passport, o que está publicado é: conferir **Acesso via API** / **Acesso à API**, **Conexões na API**, reconectar o banco na Carteira se o consentimento do banco tiver caído, e copiar de novo o `itemId`. Se a Pluggy passar a mostrar uma data de expiração no Passport, ela prevalece sobre este texto.

## Depois de renovar

**Não assuma que o itemId continua o mesmo.** A Pluggy avisa para conferir em qual item os dados estão após nova autorização. Se o id mudar, atualize `ITEM_IDS` no `.env` e rode o setup de novo.

Excluir a conta Meu Pluggy / Passport encerra o acesso na hora.
