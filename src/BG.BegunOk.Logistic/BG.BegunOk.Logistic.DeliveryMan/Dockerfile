FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY index.html app.js tracking.js tracking.js style.css healthz icon-192.png icon-512.png manifest.json sw.js /usr/share/nginx/html/
EXPOSE 8080
