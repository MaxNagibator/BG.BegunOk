FROM nginx:stable-alpine
COPY WebShared/nginx.conf /etc/nginx/conf.d/default.conf
COPY WebShared/app.js WebShared/style.css WebShared/healthz WebShared/icon-192.png /usr/share/nginx/html/
COPY BG.BegunOk.Logistic.DeliveryMan/ /usr/share/nginx/html/
EXPOSE 8080
