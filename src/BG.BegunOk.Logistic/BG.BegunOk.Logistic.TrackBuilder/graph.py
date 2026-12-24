"""Read an OpenStreetMap snapshot and calculate pedestrian routes."""

from collections import defaultdict
from heapq import heappop, heappush
from itertools import pairwise
from math import asin, cos, radians, sin, sqrt
import json

WALKABLE = {
    "primary", "primary_link", "secondary", "secondary_link", "tertiary",
    "tertiary_link", "unclassified", "residential", "living_street",
    "service", "pedestrian", "track", "footway", "path", "steps", "cycleway", "corridor",
}
BLOCKED = {"no", "private", "customers", "delivery", "permit"}
FOOT_ALLOWED = {"yes", "designated", "permissive", "official"}
WALK_METERS_PER_SECOND = 1.25


def distance(first, second):
    lon_a, lat_a = map(radians, first)
    lon_b, lat_b = map(radians, second)
    h = sin((lat_b - lat_a) / 2) ** 2 + cos(lat_a) * cos(lat_b) * sin((lon_b - lon_a) / 2) ** 2
    return 12_742_000 * asin(sqrt(min(1, h)))


def permits_walk(tags):
    foot = tags.get("foot")
    return (foot not in BLOCKED and
            (tags.get("access") not in BLOCKED or foot in FOOT_ALLOWED))


class Graph:
    def __init__(self, path):
        with path.open(encoding="utf-8-sig") as source:
            data = json.load(source)
        nodes = {}
        blocked = set()
        ways = []
        for element in data["elements"]:
            if element["type"] == "node":
                node = element["id"]
                nodes[node] = (element["lon"], element["lat"])
                tags = element.get("tags", {})
                if not permits_walk(tags) or (tags.get("barrier") == "wall" and tags.get("foot") not in FOOT_ALLOWED):
                    blocked.add(node)
            elif element["type"] == "way":
                ways.append(element)

        self.edges = defaultdict(list)
        self.points = {}
        for way in ways:
            tags = way.get("tags", {})
            if (tags.get("highway") not in WALKABLE or tags.get("area") == "yes" or
                    not permits_walk(tags) or (tags.get("highway") == "cycleway" and tags.get("foot") not in FOOT_ALLOWED)):
                continue
            direction = tags.get("oneway:foot")
            for left, right in pairwise(way["nodes"]):
                if left not in nodes or right not in nodes or left in blocked or right in blocked or left == right:
                    continue
                self.points[left], self.points[right] = nodes[left], nodes[right]
                meters = distance(nodes[left], nodes[right])
                speed = 0.8 if tags["highway"] == "steps" else WALK_METERS_PER_SECOND
                if direction != "-1":
                    self.edges[left].append((right, meters, meters / speed))
                if direction not in {"yes", "1", "true"}:
                    self.edges[right].append((left, meters, meters / speed))
        if not self.points:
            raise ValueError("The snapshot has no pedestrian edges.")

        self.grid = defaultdict(list)
        for node, (lon, lat) in self.points.items():
            self.grid[int(lon * 500), int(lat * 500)].append(node)
        self.timestamp = data.get("osm3s", {}).get("timestamp_osm_base")

    def snap(self, point):
        col, row = (int(value * 500) for value in point)
        candidates = (
            node for x in range(col - 3, col + 4)
            for y in range(row - 2, row + 3) for node in self.grid.get((x, y), ())
        )
        nearest = min(candidates, key=lambda node: distance(point, self.points[node]), default=None)
        if nearest is None or distance(point, self.points[nearest]) > 220:
            raise ValueError("No pedestrian street within 220 metres of a waypoint.")
        return nearest

    def leg(self, start, end):
        costs = {start: 0.0}
        previous = {}
        queue = [(0.0, 0.0, start)]
        while queue:
            _, seconds, node = heappop(queue)
            if seconds != costs[node]:
                continue
            if node == end:
                path = [end]
                meters = 0.0
                while path[-1] != start:
                    parent, edge_length = previous[path[-1]]
                    path.append(parent)
                    meters += edge_length
                return list(reversed(path)), meters, seconds
            for neighbor, meters, duration in self.edges.get(node, ()):
                arrival = seconds + duration
                if arrival >= costs.get(neighbor, float("inf")):
                    continue
                costs[neighbor] = arrival
                previous[neighbor] = (node, meters)
                estimate = distance(self.points[neighbor], self.points[end]) / WALK_METERS_PER_SECOND
                heappush(queue, (arrival + estimate, arrival, neighbor))
        raise ValueError("No connected pedestrian route between the waypoints.")

    def route(self, coordinates):
        stops = [self.snap(point) for point in coordinates]
        track = []
        segments = []
        for start, end in pairwise(stops):
            path, meters, seconds = self.leg(start, end)
            track.extend(self.points[node] for node in (path[1:] if track else path))
            segments.append({"distance": round(meters, 1), "duration": round(seconds, 1)})
        if len(track) == 1:
            track.append(track[0])
        return track, segments
