"""Run the Tomsk walking router without network access to a maps provider."""

from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import math
import os
from pathlib import Path

from urllib.parse import parse_qs, urlsplit

from addresses import Addresses
from graph import Graph

DATA = Path(os.environ.get("TRACK_DATA", str(Path(__file__).parent / "data" / "tomsk.json")))
MAX_BODY = 8192


class Router(BaseHTTPRequestHandler):
    def reply(self, status, payload):
        encoded = json.dumps(payload, ensure_ascii=False).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(encoded)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(encoded)

    def do_GET(self):
        target = urlsplit(self.path)
        if target.path == "/addresses":
            query = parse_qs(target.query).get("q", [""])[0].strip()
            if not 3 <= len(query) <= 120:
                return self.reply(400, {"message": "Enter at least three address characters"})
            if self.server.addresses is None:
                return self.reply(503, {"message": "Tomsk address snapshot has not been loaded"})
            return self.reply(200, self.server.addresses.search(query))
        if self.path != "/healthz":
            return self.reply(404, {"message": "Not found"})
        graph = self.server.graph
        if graph is None:
            return self.reply(503, {"message": "Tomsk snapshot has not been loaded"})
        self.reply(200, {"nodes": len(graph.points), "osmTimestamp": graph.timestamp})

    def do_POST(self):
        if self.path != "/v2/directions/foot-walking/geojson":
            return self.reply(404, {"message": "Not found"})
        graph = self.server.graph
        if graph is None:
            return self.reply(503, {"message": "Tomsk snapshot has not been loaded"})
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            length = 0
        if not 0 < length <= MAX_BODY:
            return self.reply(400, {"message": "Invalid request size"})
        try:
            payload = json.loads(self.rfile.read(length))
            points = payload["coordinates"]
            if not isinstance(points, list) or not 2 <= len(points) <= 3:
                raise ValueError
            for point in points:
                if not isinstance(point, list) or len(point) != 2:
                    raise ValueError
                for value, bound in zip(point, [180, 90]):
                    if type(value) not in (int, float) or not -bound <= value <= bound or not math.isfinite(value):
                        raise ValueError
        except (ValueError, KeyError, TypeError):
            return self.reply(400, {"message": "Send two or three [longitude, latitude] points"})
        try:
            track, segments = graph.route(points)
        except ValueError as error:
            return self.reply(422, {"message": str(error)})
        self.reply(200, {
            "type": "FeatureCollection",
            "features": [{
                "type": "Feature",
                "geometry": {"type": "LineString", "coordinates": track},
                "properties": {"segments": segments},
            }],
            "attribution": "© OpenStreetMap contributors",
        })


if __name__ == "__main__":
    graph = None
    try:
        graph = Graph(DATA)
    except (OSError, ValueError, KeyError) as error:
        print(f"Snapshot unavailable: {error}", flush=True)
    addresses = None
    try:
        addresses = Addresses(DATA.with_name("addresses.json"))
    except (OSError, ValueError, KeyError) as error:
        print(f"Address snapshot unavailable: {error}", flush=True)
    with ThreadingHTTPServer((os.environ.get("TRACK_BIND", "127.0.0.1"), int(os.environ.get("PORT", "8080"))), Router) as server:
        server.graph = graph
        server.addresses = addresses
        server.serve_forever()
