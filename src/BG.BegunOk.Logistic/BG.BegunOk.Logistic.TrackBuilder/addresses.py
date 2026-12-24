"""Search the local Tomsk address snapshot."""

import json
import re


def tokens(value):
    aliases = {"ул": "", "улица": "", "проспект": "", "пр": "", "томск": "", "дом": "", "д": ""}
    return tuple(word for token in re.findall(r"[а-яa-z0-9]+", value.casefold().replace("ё", "е"))
                 if (word := aliases.get(token, token)))


class Addresses:
    def __init__(self, path):
        with path.open(encoding="utf-8-sig") as source:
            data = json.load(source)
        records = {}
        for element in sorted(data["elements"], key=lambda item: "center" not in item):
            tags = element.get("tags", {})
            street, house = tags.get("addr:street"), tags.get("addr:housenumber")
            point = element.get("center", element)
            if street and house and "lat" in point and "lon" in point:
                label = f"{street}, {house}"
                records.setdefault(label.casefold(), (tokens(label), tokens(house), label, point["lat"], point["lon"]))
        self.records = tuple(records.values())

    def search(self, query):
        words = tokens(query)
        if not words:
            return []
        matches = []
        for indexed, house, label, latitude, longitude in self.records:
            if all(word in indexed if word.isdigit() else any(part.startswith(word) for part in indexed)
                   for word in words):
                exact = sum(word in indexed for word in words)
                house_rank = 0 if words[-1:] == house else 1
                matches.append((house_rank, -exact, label, latitude, longitude))
        matches.sort()
        return [{"label": label, "point": {"latitude": latitude, "longitude": longitude}}
                for _, _, label, latitude, longitude in matches[:8]]
