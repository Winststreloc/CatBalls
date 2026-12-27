#!/usr/bin/env python3
"""Downloads the APK that Google Play made from an uploaded build, signed with the same key as the Play version.

Usage: google_play_apk.py <build number> <output.apk>. It fits every phone and changes nothing in Google Play.
Needs the service account's JSON key in PLAY_SERVICE_ACCOUNT_JSON.
"""
import json
import pathlib
import sys
import urllib.error
import urllib.parse
import urllib.request

from google_play_data import STORE, ApiError, Play


def main():
    build, output = int(sys.argv[1]), pathlib.Path(sys.argv[2])
    play = Play(json.loads((STORE / "google-play.json").read_text(encoding="utf-8"))["packageName"])
    keys = play.call("GET", f"/generatedApks/{build}").get("generatedApks", [])
    found = next((k for k in keys if k.get("generatedUniversalApk")), None)
    if not found:
        sys.exit(f"::error::Google Play has no universal APK of build {build}")
    download = urllib.parse.quote(found["generatedUniversalApk"]["downloadId"], safe="")
    request = urllib.request.Request(f"{play.root}/generatedApks/{build}/downloads/{download}:download?alt=media", headers=play.headers)
    try:
        with urllib.request.urlopen(request, timeout=300) as response:
            output.write_bytes(response.read())
    except urllib.error.HTTPError as error:
        raise ApiError(error.code, "the APK download was refused") from None
    print(f"Build {build}: {output.stat().st_size / 1e6:.0f} MB, signing certificate SHA-256 {found['certificateSha256Hash']}")


if __name__ == "__main__":
    try:
        main()
    except ApiError as error:
        sys.exit(f"::error::Google Play refused: {error}")
