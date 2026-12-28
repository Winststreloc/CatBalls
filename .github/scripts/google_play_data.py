#!/usr/bin/env python3
"""Compares Google Play Console with store/google-play.json and fills in what is empty.

--apply adds the boosts. --send-listing fills in the store listing. That is separate, because Google does not let
the API save this app's listing as a draft: saving also sends it for review. --data-safety replaces the answers of
the Data safety form with store/google-play-data-safety.csv. Google offers no way to read them back.

Never overwrites a filled field, except our own old description (the text whose MD5 is in descriptionReplacesMd5).
Never deletes anything or releases a build. The boosts come from store/app-store.json,
so both stores sell the same. The repository is public, so contact details are named only as set or empty.
Uses only the standard library and openssl. Needs the service account's JSON key in PLAY_SERVICE_ACCOUNT_JSON.
"""
import argparse
import hashlib
import json
import os
import pathlib
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request
from base64 import urlsafe_b64encode
from decimal import Decimal

API = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/"
STORE = pathlib.Path(__file__).resolve().parents[2] / "store"
IMAGES = ("icon", "featureGraphic", "phoneScreenshots")
IOS_TO_PLAY = {"en-US": "en-US", "ru": "ru-RU"}
problems = []


class ApiError(Exception):
    def __init__(self, status, text):
        super().__init__(f"HTTP {status}: {text}")
        self.status = status


def send(url, data=None, headers=None, method="GET", attempt=0, timeout=60):
    request = urllib.request.Request(url, data=data, headers=headers or {}, method=method)
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            text = response.read()
            return json.loads(text) if text else {}
    except urllib.error.HTTPError as error:
        # Only reads are repeated: a failed write may have worked, and the next run shows what is missing.
        if method == "GET" and error.code in (429, 500, 502, 503) and attempt < 3:
            time.sleep(5 * (attempt + 1))
            return send(url, data, headers, method, attempt + 1, timeout)
        try:
            found = json.loads(error.read())
            text = found["error"]["message"] if isinstance(found["error"], dict) else f"{found['error']}: {found.get('error_description')}"
        except (ValueError, KeyError):
            text = "no details"
        raise ApiError(error.code, text) from None


def read_key():
    try:
        key = json.loads(os.environ.get("PLAY_SERVICE_ACCOUNT_JSON", ""))
        email, private = key["client_email"], key["private_key"]
    except (ValueError, KeyError, TypeError):
        sys.exit("::error::PLAY_SERVICE_ACCOUNT_JSON is missing or is not a service account key. Paste the whole .json file into the secret.")
    for value in (email, key.get("project_id"), key.get("client_id")):
        if value:
            print(f"::add-mask::{value}")
    return email, private


def sign_in():
    email, private = read_key()

    def part(value):
        return urlsafe_b64encode(value).rstrip(b"=").decode()

    now = int(time.time())
    claims = {"iss": email, "scope": "https://www.googleapis.com/auth/androidpublisher",
              "aud": "https://oauth2.googleapis.com/token", "iat": now, "exp": now + 900}
    text = ".".join(part(json.dumps(p).encode()) for p in ({"alg": "RS256", "typ": "JWT"}, claims))
    with tempfile.NamedTemporaryFile("w") as file:  # readable only by this user, removed on close
        file.write(private)
        file.flush()
        signature = subprocess.run(["openssl", "dgst", "-sha256", "-sign", file.name],
                                   input=text.encode(), capture_output=True, check=True).stdout
    body = urllib.parse.urlencode({"grant_type": "urn:ietf:params:oauth:grant-type:jwt-bearer",
                                   "assertion": f"{text}.{part(signature)}"}).encode()
    return send("https://oauth2.googleapis.com/token", body, method="POST")["access_token"]


class Play:
    def __init__(self, package):
        self.root = API + package
        self.apply = False
        self.headers = {"Authorization": "Bearer " + sign_in(), "Content-Type": "application/json"}

    def call(self, method, path, body=None, **query):
        url = self.root + path + ("?" + urllib.parse.urlencode(query) if query else "")
        return send(url, None if body is None else json.dumps(body).encode(), self.headers, method)

    def upload(self, path, file):
        send(self.root.replace("/androidpublisher/v3", "/upload/androidpublisher/v3") + path + "?uploadType=media",
             file.read_bytes(), {**self.headers, "Content-Type": "image/png" if file.suffix == ".png" else "image/jpeg"}, "POST")

    def change(self, what, action):
        """Runs one change, or only names it in a read run. A failure does not stop the other changes."""
        if not self.apply:
            print(f"  WOULD FILL {what}")
            return False
        try:
            action()
            print(f"  FILLED     {what}")
            return True
        except ApiError as error:
            print(f"  FAILED     {what}: {error}")
            problems.append(what)
            return False


def sync_listing(play, want):
    print("\n== Store listing")
    edit = f"/edits/{play.call('POST', '/edits', {})['id']}"
    changed = committed = False
    try:
        details = play.call("GET", f"{edit}/details")
        print(f"  default language {details.get('defaultLanguage')},", ", ".join(
            f"{k} {'set' if details.get(k) else 'EMPTY'}" for k in ("contactEmail", "contactWebsite", "contactPhone")))
        empty = {k: v for k, v in want["details"].items() if not details.get(k)}
        if empty:
            changed |= play.change(", ".join(empty), lambda: play.call("PATCH", f"{edit}/details", empty))
        for track in play.call("GET", f"{edit}/tracks").get("tracks", []):
            releases = [(r.get("status"), r.get("versionCodes")) for r in track.get("releases", [])]
            if releases:
                print(f"  track {track['track']}: {releases}")
        have = {l["language"]: l for l in play.call("GET", f"{edit}/listings").get("listings", [])}
        print("  languages:", sorted(have))
        for language, text in want["listing"].items():
            empty = {}
            for key, value in text.items():
                old = have.get(language, {}).get(key)
                if not old:
                    empty[key] = value
                elif old == value:
                    print(f"  same       {language} {key}")
                elif key == "fullDescription" and hashlib.md5(old.encode()).hexdigest() == want["descriptionReplacesMd5"].get(language):
                    print(f"  OLD OURS   {language} {key}, to be replaced")
                    empty[key] = value
                else:
                    print(f"  KEPT YOURS {language} {key}: {old!r}")
            if empty:
                method = "PATCH" if language in have else "PUT"
                changed |= play.change(f"{language} {', '.join(empty)}", lambda: play.call(
                    method, f"{edit}/listings/{language}", {"language": language, **empty}))
        for language in sorted(have):
            pictures = {kind: len(play.call("GET", f"{edit}/listings/{language}/{kind}").get("images", [])) for kind in IMAGES}
            print(f"  {language} pictures:", pictures)
            if language in want["phoneScreenshots"]:
                files = {"featureGraphic": [STORE / want["featureGraphic"]],
                         "phoneScreenshots": sorted((STORE / want["phoneScreenshots"][language]).glob("*.jpg"))}
                assert 2 <= len(files["phoneScreenshots"]) <= 8, f"{language} must have 2 to 8 screenshots"
                for kind, paths in files.items():
                    if not pictures[kind]:
                        changed |= play.change(f"{language} {kind}: {len(paths)}", lambda: [
                            play.upload(f"{edit}/listings/{language}/{kind}", path) for path in paths])
            # Other languages show the default language's icon.
            if language == details.get("defaultLanguage") and not pictures["icon"]:
                changed |= play.change(f"{language} icon", lambda: play.upload(f"{edit}/listings/{language}/icon", STORE / want["icon"]))
        if changed and problems:
            print("  NOT SAVED: a change above failed, so nothing was sent to Google")
        elif changed:
            committed = play.change("listing saved and sent for review", lambda: play.call("POST", f"{edit}:commit"))
    finally:
        if not committed:
            try:
                play.call("DELETE", edit)
            except ApiError as error:  # An unsaved edit changes nothing and expires by itself.
                print(f"  The unsaved edit was not removed: {error}")


def money(price):
    whole, _, cents = price.partition(".")
    return {"currencyCode": "USD", "units": whole, "nanos": int(cents.ljust(9, "0"))}


def amount(price):
    return f"{Decimal(price.get('units', 0)) + Decimal(price.get('nanos', 0)) / 10**9:.2f} {price['currencyCode']}"


def create_product(play, product, listings):
    prices = play.call("POST", "/pricing:convertRegionPrices", {"price": money(product["priceUSD"])})
    regions = prices["convertedRegionPrices"]
    if amount(regions["US"]["price"]) != f"{product['priceUSD']} USD":
        raise ApiError(0, f"Google turned the USA price into {amount(regions['US']['price'])}")
    other = prices["convertedOtherRegionsPrice"]
    play.call("PATCH", f"/onetimeproducts/{product['productId']}", {
        "packageName": play.root.rsplit("/", 1)[1], "productId": product["productId"], "listings": listings,
        "purchaseOptions": [{
            "purchaseOptionId": "buy", "buyOption": {"legacyCompatible": True},
            "regionalPricingAndAvailabilityConfigs": [
                {"regionCode": code, "price": region["price"], "availability": "AVAILABLE"} for code, region in regions.items()],
            "newRegionsConfig": {"usdPrice": other["usdPrice"], "eurPrice": other["eurPrice"], "availability": "AVAILABLE"}}],
    }, allowMissing="true", updateMask="listings,purchaseOptions", **{"regionsVersion.version": prices["regionVersion"]["version"]})


def sync_products(play, products):
    print("\n== In-app products")
    have = {p["productId"]: p for p in play.call("GET", "/oneTimeProducts", pageSize=100).get("oneTimeProducts", [])}
    print("  in the store now:", sorted(have))
    for product in products:
        product_id = product["productId"]
        print(f"\n  -- {product_id}")
        listings = [{"languageCode": IOS_TO_PLAY[locale], "title": text["name"], "description": text["description"]}
                    for locale, text in product["localizations"].items()]
        if product_id not in have:
            if not play.change(f"new product, ${product['priceUSD']}, all countries", lambda: create_product(play, product, listings)):
                continue
            item = play.call("GET", f"/oneTimeProducts/{product_id}")
        else:
            item = have[product_id]
            known = {l["languageCode"] for l in item.get("listings", [])}
            new = [l for l in listings if l["languageCode"] not in known]
            print("  kept       languages", sorted(known))
            if new:
                play.change(f"languages {[l['languageCode'] for l in new]}", lambda: play.call(
                    "PATCH", f"/onetimeproducts/{product_id}", {**item, "listings": item.get("listings", []) + new},
                    updateMask="listings", **{"regionsVersion.version": item["regionsVersion"]["version"]}))
        for option in item.get("purchaseOptions", []):
            option_id, regions = option["purchaseOptionId"], option.get("regionalPricingAndAvailabilityConfigs", [])
            usa = next((amount(r["price"]) for r in regions if r["regionCode"] == "US" and "price" in r), None)
            print(f"  option {option_id}: {option.get('state')}, {len(regions)} countries, USA {usa}, planned {product['priceUSD']}")
            if option.get("state") == "DRAFT":
                play.change(f"option {option_id} active", lambda: play.call(
                    "POST", f"/oneTimeProducts/{product_id}/purchaseOptions:batchUpdateStates", {"requests": [
                        {"activatePurchaseOptionRequest": {"packageName": item["packageName"], "productId": product_id,
                                                           "purchaseOptionId": option_id}}]}))


def send_data_safety(play, file):
    print("\n== Data safety form")
    play.change("data safety answers", lambda: play.call("POST", "/dataSafety", {"safetyLabels": file.read_text(encoding="utf-8")}))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--apply", action="store_true", help="add missing boosts; without it they are only shown")
    parser.add_argument("--send-listing", action="store_true", help="fill in the listing, which also sends it to Google for review")
    parser.add_argument("--data-safety", action="store_true", help="replace the answers of the Data safety form")
    args = parser.parse_args()
    want = json.loads((STORE / "google-play.json").read_text(encoding="utf-8"))
    products = json.loads((STORE / "app-store.json").read_text(encoding="utf-8"))["purchases"]
    for language, text in want["listing"].items():
        for key, limit in (("title", 30), ("shortDescription", 80), ("fullDescription", 4000)):
            assert len(text[key]) <= limit, f"{language} {key} is over {limit} characters"
    try:
        play = Play(want["packageName"])
    except ApiError as error:
        sys.exit(f"::error::Google refused the key: {error}")
    for step, data, apply in ((sync_listing, want, args.send_listing), (sync_products, products, args.apply),
                              (send_data_safety, STORE / "google-play-data-safety.csv", args.data_safety)):
        play.apply = apply
        try:
            step(play, data)
        except ApiError as error:
            print(f"  STOPPED {step.__name__}: {error}")
            problems.append(step.__name__)
    if problems:
        sys.exit("\nNot done: " + ", ".join(problems))


if __name__ == "__main__":
    main()
