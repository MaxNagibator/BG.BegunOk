FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY index.html app.js style.css healthz icon-192.png /usr/share/nginx/html/
EXPOSE 8080
