#!/usr/bin/env python3
"""Puts a signed .aab on a Google Play testing track, in place of the release that is there.

Usage: google_play_release.py <bundle.aab> <internal|alpha>. Google calls the first closed testing track "alpha".
Saving also sends the release to Google for review. The production track is refused on purpose.
Needs the service account's JSON key in PLAY_SERVICE_ACCOUNT_JSON.
"""
import hashlib
import json
import pathlib
import sys

from google_play_data import STORE, ApiError, Play, send

TRACKS = ("internal", "alpha")


def releases(play, edit, track):
    found = play.call("GET", f"{edit}/tracks/{track}").get("releases", [])
    return [(r.get("status"), r.get("versionCodes", [])) for r in found]


def upload(play, edit, file):
    data = file.read_bytes()
    digest = hashlib.sha256(data).hexdigest()
    for bundle in play.call("GET", f"{edit}/bundles").get("bundles", []):
        if bundle["sha256"] == digest:
            print("Google already has this bundle")
            return bundle["versionCode"]
    print(f"Uploading {file.name}, {len(data) / 1e6:.0f} MB")
    url = play.root.replace("/androidpublisher/v3", "/upload/androidpublisher/v3") + f"{edit}/bundles?uploadType=media"
    return send(url, data, {**play.headers, "Content-Type": "application/octet-stream"}, "POST", timeout=300)["versionCode"]


def main():
    file, track = pathlib.Path(sys.argv[1]), sys.argv[2]
    if track not in TRACKS:
        sys.exit(f"::error::Only these tracks are allowed: {', '.join(TRACKS)}")
    play = Play(json.loads((STORE / "google-play.json").read_text(encoding="utf-8"))["packageName"])
    edit = f"/edits/{play.call('POST', '/edits', {})['id']}"
    committed = False
    try:
        before = releases(play, edit, track)
        print(f"Track {track} before: {before}")
        code = int(upload(play, edit, file))
        newest = max((int(c) for _, codes in before for c in codes), default=0)
        if code <= newest:
            sys.exit(f"::error::Build {code} is not newer than build {newest} on the track")
        play.call("PUT", f"{edit}/tracks/{track}", {
            "track": track, "releases": [{"versionCodes": [str(code)], "status": "completed"}]})
        play.call("POST", f"{edit}:commit")
        committed = True
        print(f"Saved build {code} on track {track} and sent it to Google")
    finally:
        if not committed:
            play.call("DELETE", edit)
            print("Nothing was changed in Google Play")

    edit = f"/edits/{play.call('POST', '/edits', {})['id']}"
    after = releases(play, edit, track)
    play.call("DELETE", edit)
    print(f"Track {track} now: {after}")
    if after != [("completed", [str(code)])]:
        sys.exit(f"::error::Google Play does not show build {code} on the track")


if __name__ == "__main__":
    try:
        main()
    except ApiError as error:
        sys.exit(f"::error::Google Play refused: {error}")
