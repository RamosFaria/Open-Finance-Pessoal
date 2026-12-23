# Stage 1: build de produção do site React (Vite + TypeScript)
FROM node:22-alpine AS build
WORKDIR /app

COPY web/package.json web/package-lock.json ./
RUN npm ci

COPY web/ ./
ARG VITE_API_URL=http://127.0.0.1:5106
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

# Stage 2: Nginx sem privilégios de root (porta 8080, usuário nginx / UID 101)
FROM nginxinc/nginx-unprivileged:1.31-alpine AS runtime

COPY web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

USER 101

EXPOSE 8080

CMD ["nginx", "-g", "daemon off;"]
