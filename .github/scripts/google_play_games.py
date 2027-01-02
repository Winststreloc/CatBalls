#!/usr/bin/env python3
"""Compares the Play Games Services project with store/achievements.json and, with --apply, adds what is missing as drafts.

Texts go in English first when the project lacks the other languages of the store listing. Add those languages in Play
Console, Edit properties, and run this again. It never deletes or publishes anything. When everything exists, prints games-ids.xml for the game.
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


def languages_of(detail):
    return {t["locale"] for t in detail.get("name", {}).get("translations", [])}


def english_only(body):
    draft = dict(body["draft"])
    for key in ("name", "description"):
        if key in draft:
            draft[key] = {"translations": [t for t in draft[key]["translations"] if t["locale"] == "en-US"]}
    return {**body, "draft": draft}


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
                    try:
                        item = send(f"{ROOT}{app_id}/{kind}", json.dumps(body).encode(), headers, "POST")
                        print(f"  ADDED   {title}")
                    except ApiError as error:
                        if "is not supported by the application" not in str(error):
                            raise
                        item = send(f"{ROOT}{app_id}/{kind}", json.dumps(english_only(body)).encode(), headers, "POST")
                        print(f"  ADDED   {title}, only in English: {error}")
                except ApiError as error:
                    print(f"  FAILED  {title}: {error}")
            elif not item:
                print(f"  WOULD ADD {title}")
            elif languages_of(body["draft"]) - languages_of(item.get("draft", {})):
                lacking = sorted(languages_of(body["draft"]) - languages_of(item.get("draft", {})))
                try:
                    if apply:
                        changed = {**item, "draft": {**item.get("draft", {}), **{
                            k: v for k, v in body["draft"].items() if k in ("name", "description")}}}
                        send(f"{ROOT.replace('applications/', '')}{kind}/{item['id']}", json.dumps(changed).encode(), headers, "PUT")
                    print(f"  {'FILLED ' if apply else 'LACKS  '} {title} {lacking}")
                except ApiError as error:
                    print(f"  FAILED  {title} {lacking}: {error}")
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
