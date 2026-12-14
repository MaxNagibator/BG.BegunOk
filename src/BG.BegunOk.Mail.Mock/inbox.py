import json
from datetime import datetime, timezone
from html import escape
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Lock

inbox = Path("/data/messages.jsonl")
inbox_lock = Lock()
favicon = """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64">
<rect width="64" height="64" rx="14" fill="#b83c00"/>
<rect x="11" y="17" width="42" height="30" rx="5" fill="#fff7f0"/>
<path d="m13 21 19 14 19-14" fill="none" stroke="#b83c00" stroke-width="4" stroke-linejoin="round"/>
</svg>"""
fields = ("to", "subject", "body")


class InboxHandler(BaseHTTPRequestHandler):
    def send_content(self, status, content, content_type="text/plain"):
        body = content.encode()
        self.send_response(status)
        self.send_header("Content-Type", content_type + "; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        if self.path == "/healthz":
            try:
                with inbox_lock, inbox.open("a", encoding="utf-8"):
                    pass
            except OSError:
                self.send_content(503, "Unavailable")
            else:
                self.send_content(200, "Healthy")
            return
        if self.path in ("/favicon.svg", "/favicon.ico"):
            self.send_content(200, favicon, "image/svg+xml")
            return
        if self.path != "/":
            self.send_error(404)
            return
        try:
            with inbox_lock:
                lines = inbox.read_text(encoding="utf-8").splitlines() if inbox.exists() else []
            messages = [json.loads(line) for line in reversed(lines)]
        except (OSError, ValueError):
            self.send_content(503, "Почтовый ящик недоступен")
            return

        cards = "".join(
            f'<article><h2>{escape(mail["subject"])}</h2>'
            f'<p>Кому: {escape(mail["to"])} · {escape(mail["receivedAt"])}</p>'
            f'<pre>{escape(mail["body"])}</pre></article>'
            for mail in messages
        )
        self.send_content(200, """<!doctype html>
<html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Тестовая почта</title><link rel="icon" type="image/svg+xml" href="/favicon.svg">
<style>
body{font:16px/1.5 system-ui;max-width:760px;margin:2rem auto;padding:0 1rem;background:#fff7f0}
article{background:white;border:1px solid #efded1;border-radius:12px;padding:1rem;margin:1rem 0;overflow-wrap:anywhere}
h2{margin:0} pre{white-space:pre-wrap;font:inherit}
</style>
<h1>Тестовая почта</h1><a href="/">Обновить</a>
""" + (cards or "<p>Писем пока нет.</p>"), "text/html")

    def do_POST(self):
        if self.path != "/messages":
            self.send_error(404)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if not 0 < length <= 65536:
                raise ValueError()
            payload = json.loads(self.rfile.read(length))
            if not isinstance(payload, dict) or any(
                not isinstance(payload.get(field), str) or not payload[field].strip() for field in fields
            ):
                raise ValueError()
        except ValueError:
            self.send_content(400, "Expected to, subject and body")
            return

        message = {field: payload[field] for field in fields}
        message["receivedAt"] = datetime.now(timezone.utc).isoformat()
        try:
            with inbox_lock, inbox.open("a", encoding="utf-8") as file:
                file.write(json.dumps(message, ensure_ascii=False) + "\n")
        except OSError:
            self.send_content(503, "Unavailable")
        else:
            self.send_content(201, "Saved")


ThreadingHTTPServer(("0.0.0.0", 8080), InboxHandler).serve_forever()
