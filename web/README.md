# Site (React + Vite)

Interface local do Open Finance Pessoal. O guia completo do repositório está no [README da raiz](../README.md).

## Desenvolvimento

Com a API em `http://127.0.0.1:5106`:

```bash
npm ci
npm run dev
```

O Vite sobe em `http://127.0.0.1:5173`. A URL da API pode ser alterada com `VITE_API_URL`.

## Build

```bash
npm ci
npm run build
```

O Docker Compose já constrói este site e publica só em `127.0.0.1:5173`.
