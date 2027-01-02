#!/usr/bin/env python3
"""Compares the Play Games Services project with store/achievements.json and, with --apply, adds what is missing as drafts.

Never changes, deletes or publishes anything. When everything exists, prints games-ids.xml for the game.
Google has no way to send the icons: add them in Play Console. Needs PLAY_SERVICE_ACCOUNT_JSON.
"""
import json
import pathlib
import sys
from xml.sax.saxutils import escape

from google_play_data import ApiError, send, sign_in

ROOT = "https://gamesconfiguration.googleapis.com/games/v1configuration/applications/"
STORE = pathlib.Path(__file__).resolve().parents[2] / "store"
TO_PLAY = {"ru": "ru-RU", "it": "it-IT"}


def bundle(texts):
    """Only the languages of the store listing: Google refuses a language the game does not have."""
    languages = json.loads((STORE / "google-play.json").read_text(encoding="utf-8"))["listing"]
    found = {TO_PLAY.get(locale, locale): value for locale, value in texts.items()}
    return {"translations": [{"locale": locale, "value": found[locale]} for locale in languages]}


def english(item):
    detail = item.get("draft") or item.get("published") or {}
    return [t["value"] for t in detail.get("name", {}).get("translations", []) if t["locale"].startswith("en")]


def main():
    apply = "--apply" in sys.argv
    want = json.loads((STORE / "achievements.json").read_text(encoding="utf-8"))
    app_id = want["playAppId"]
    headers = {"Authorization": "Bearer " + sign_in(), "Content-Type": "application/json"}
    board = want["leaderboard"]
    plan = {
        "leaderboards": [(board["playName"], board["names"]["en-US"], {
            "scoreOrder": "LARGER_IS_BETTER",
            "draft": {"name": bundle(board["names"]), "scoreFormat": {"numberFormatType": "NUMERIC", "numDecimalPlaces": 0}}})],
        "achievements": [(a["playName"], a["texts"]["en-US"]["name"], {
            "achievementType": "STANDARD", "initialState": "REVEALED",
            "draft": {"name": bundle({k: t["name"] for k, t in a["texts"].items()}),
                      "description": bundle({k: t["description"] for k, t in a["texts"].items()}),
                      "pointValue": a["points"]}}) for a in want["achievements"]]}
    ids, missing = [], []
    for kind, items in plan.items():
        try:
            have = send(f"{ROOT}{app_id}/{kind}?maxResults=200", headers=headers).get("items", [])
        except ApiError as error:
            sys.exit(f"::error::Cannot read {kind}: {error}")
        print(f"{kind} in Play Console now: {[english(i) for i in have]}")
        for play_name, title, body in items:
            item = next((i for i in have if title in english(i)), None)
            if not item and apply:
                try:
                    item = send(f"{ROOT}{app_id}/{kind}", json.dumps(body).encode(), headers, "POST")
                    print(f"  ADDED   {title}")
                except ApiError as error:
                    print(f"  FAILED  {title}: {error}")
            elif not item:
                print(f"  WOULD ADD {title}")
            if item:
                ids.append((play_name, item["id"]))
            else:
                missing.append(title)
    if missing:
        if apply:
            sys.exit("Not done: " + ", ".join(missing))
        return
    print('<?xml version="1.0" encoding="utf-8"?>\n<resources>')
    for name, value in [("app_id", app_id), *ids]:
        print(f'    <string name="{name}" translatable="false">{escape(value)}</string>')
    print("</resources>")


if __name__ == "__main__":
    main()
