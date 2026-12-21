FROM node:24-alpine AS build
WORKDIR /app
COPY src/BG.BegunOk.Orders/BG.BegunOk.Orders.UserPortal/package*.json ./
RUN npm ci
COPY src/BG.BegunOk.Orders/BG.BegunOk.Orders.UserPortal/ ./
RUN npm run build

FROM nginx:stable-alpine
COPY src/BG.BegunOk.Orders/BG.BegunOk.Orders.UserPortal/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/ /usr/share/nginx/html/
EXPOSE 8080
