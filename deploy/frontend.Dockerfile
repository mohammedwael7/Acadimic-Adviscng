# syntax=docker/dockerfile:1

# ---------- Build ----------
FROM node:26-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY . .
# قيم Vite بتتحط وقت الـ build، مش وقت التشغيل
# فاضية = نفس الـ origin، و src/api/client.js بيضيف /api/v1 بنفسه
ARG VITE_API_URL=
ARG VITE_USE_MOCK=true
ENV VITE_API_URL=${VITE_API_URL} \
    VITE_USE_MOCK=${VITE_USE_MOCK}
RUN npm run build

# ---------- Serve ----------
FROM nginx:1.31-alpine AS runtime
COPY --from=deploy nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
