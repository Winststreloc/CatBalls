#!/usr/bin/env python3
"""Packs store/achievements.json into the zip that Play Console imports under Play Games Services, Achievements.

Usage: google_play_achievements.py catballs-achievements.zip. Needs Pillow, because Google wants 512 pixel icons.
The languages are the ones of store/google-play.json: Google accepts only languages the game already has there.
"""
import csv
import io
import json
import pathlib
import sys
import zipfile

from PIL import Image

STORE = pathlib.Path(__file__).resolve().parents[2] / "store"
DEFAULT = "en-US"
TO_PLAY = {"ru": "ru-RU", "it": "it-IT"}


def table(rows):
    assert not any("," in str(value) for row in rows for value in row), "Google does not accept commas"
    text = io.StringIO()
    csv.writer(text, lineterminator="\n").writerows(rows)
    return text.getvalue()


def main():
    items = json.loads((STORE / "achievements.json").read_text(encoding="utf-8"))["achievements"]
    languages = set(json.loads((STORE / "google-play.json").read_text(encoding="utf-8"))["listing"]) - {DEFAULT}
    metadata, localized, icons = [], [], []
    with zipfile.ZipFile(sys.argv[1], "w", zipfile.ZIP_DEFLATED) as out:
        for order, item in enumerate(items, 1):
            english = item["texts"][DEFAULT]
            assert item["points"] % 5 == 0 and 5 <= item["points"] <= 200, f"{item['id']} points"
            metadata.append([english["name"], english["description"], "False", "", "Revealed", item["points"], order])
            icons.append([english["name"], f"{item['id']}.png"])
            for locale, text in item["texts"].items():
                locale = TO_PLAY.get(locale, locale)
                if locale in languages:
                    localized.append([english["name"], text["name"], text["description"], locale])
            picture = io.BytesIO()
            Image.open(STORE / item["image"]).resize((512, 512), Image.LANCZOS).save(picture, "PNG", optimize=True)
            out.writestr(f"{item['id']}.png", picture.getvalue())
        out.writestr("AchievementsMetadata.csv", table(metadata))
        out.writestr("AchievementsLocalizations.csv", table(localized))
        out.writestr("AchievementsIconsMappings.csv", table(icons))
    print(f"{len(items)} achievements, languages {DEFAULT}, {', '.join(sorted(languages))}")


if __name__ == "__main__":
    main()
