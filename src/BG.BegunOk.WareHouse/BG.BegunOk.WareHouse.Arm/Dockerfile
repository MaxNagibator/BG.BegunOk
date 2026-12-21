FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY index.html arm.js style.css favicon.svg healthz /usr/share/nginx/html/
EXPOSE 8080
