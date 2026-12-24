FROM python:3.13-alpine
WORKDIR /app
COPY graph.py server.py addresses.py ./
EXPOSE 8080
USER 65534:65534
CMD ["python", "-u", "server.py"]
