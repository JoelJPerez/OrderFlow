# syntax=docker/dockerfile:1
# SPA compilado y servido por nginx. Contexto de build: frontend/
#   docker build -t orderflow-web frontend

FROM node:26-alpine AS build
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund

COPY . .
# Vacío: el SPA llama a /api en su propio origen y nginx (o CloudFront) lo enruta a la API
ARG VITE_API_URL=""
ENV VITE_API_URL=$VITE_API_URL
RUN npm run build

# nginx sin root, escuchando en 8080
FROM nginxinc/nginx-unprivileged:1.29-alpine AS runtime

# Valores por defecto para Docker Compose; la plantilla se procesa con envsubst al arrancar
ENV API_UPSTREAM=http://api:8080 \
    NGINX_RESOLVER=127.0.0.11

COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --retries=3 \
    CMD wget -q --spider http://127.0.0.1:8080/nginx-health || exit 1
