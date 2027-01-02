#!/usr/bin/env python3
"""Compares App Store Connect with store/app-store.json and store/achievements.json and, with --apply, fills in what is empty.

Never overwrites a filled field, except the version number, the job's own old review picture of the boosts and its own
old description (the text whose MD5 is in descriptionReplacesMd5). Never submits for review. The repository is public, so the
output names contact fields only as set or empty. Uses only the standard library and openssl, because the
API key has the Admin role. Needs ASC_KEY_ID, ASC_ISSUER_ID and the key file path in ASC_KEY_FILE.
"""
import argparse
import base64
import hashlib
import json
import os
import pathlib
import subprocess
import sys
import time
import urllib.error
import urllib.parse
import urllib.request

API = "https://api.appstoreconnect.apple.com"
STORE = pathlib.Path(__file__).resolve().parents[2] / "store"
EDITABLE = {"PREPARE_FOR_SUBMISSION", "DEVELOPER_REJECTED", "REJECTED", "METADATA_REJECTED"}
CATEGORY_LINKS = ("primaryCategory", "primarySubcategoryOne", "primarySubcategoryTwo")
TOKEN = ""
problems = []


class ApiError(Exception):
    def __init__(self, status, text):
        super().__init__(f"HTTP {status}: {text}")
        self.status = status


def b64url(raw):
    return base64.urlsafe_b64encode(raw).rstrip(b"=").decode()


def make_token():
    now = int(time.time())
    head = {"alg": "ES256", "kid": os.environ["ASC_KEY_ID"].strip(), "typ": "JWT"}
    claims = {"iss": os.environ["ASC_ISSUER_ID"].strip(), "iat": now, "exp": now + 900, "aud": "appstoreconnect-v1"}
    text = ".".join(b64url(json.dumps(part).encode()) for part in (head, claims))
    der = subprocess.run(["openssl", "dgst", "-sha256", "-sign", os.environ["ASC_KEY_FILE"]],
                         input=text.encode(), capture_output=True, check=True).stdout
    # openssl returns DER (30 len 02 len r 02 len s). A JWT wants r and s as 32 bytes each.
    numbers, at = [], 2
    for _ in range(2):
        size = der[at + 1]
        numbers.append(int.from_bytes(der[at + 2:at + 2 + size], "big").to_bytes(32, "big"))
        at += 2 + size
    return f"{text}.{b64url(b''.join(numbers))}"


def call(method, path, body=None, **query):
    url = API + path + ("?" + urllib.parse.urlencode(query) if query else "")
    request = urllib.request.Request(url, method=method, data=json.dumps(body).encode() if body else None,
                                     headers={"Authorization": "Bearer " + TOKEN, "Content-Type": "application/json"})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=60) as response:
                text = response.read()
                return json.loads(text) if text else {}
        except urllib.error.HTTPError as error:
            raw = error.read()
            # Only reads are repeated: a repeated create could make a duplicate.
            if method == "GET" and error.code in (429, 500, 502, 503) and attempt < 3:
                time.sleep(5 * (attempt + 1))
                continue
            try:
                text = "; ".join(f"{e.get('code')}: {e.get('detail') or e.get('title')}" for e in json.loads(raw)["errors"])
            except (ValueError, KeyError):
                text = "no details"
            raise ApiError(error.code, text) from None


def find(path, **query):
    """Returns the answer, or None where Apple says the item does not exist yet."""
    try:
        answer = call("GET", path, **query)
    except ApiError as error:
        if error.status == 404:
            return None
        raise
    return answer if answer.get("data") else None


def resource(kind, attributes=None, item_id=None, **links):
    data = {"type": kind}
    if item_id:
        data["id"] = item_id
    if attributes:
        data["attributes"] = attributes
    if links:
        data["relationships"] = {name: {"data": target} for name, target in links.items()}
    return {"data": data}


def ref(kind, item_id):
    return {"type": kind, "id": item_id}


def linked(item, name):
    return (item.get("relationships", {}).get(name) or {}).get("data")


def by_locale(path):
    return {item["attributes"]["locale"]: item for item in call("GET", path, limit=50)["data"]}


class Sync:
    def __init__(self, apply):
        self.apply = apply

    def change(self, what, action):
        """Runs one change, or only names it in a read run. A failure does not stop the other changes."""
        if not self.apply:
            print(f"  WOULD FILL {what}")
            return None
        try:
            result = action()
            print(f"  FILLED     {what}")
            return result
        except ApiError as error:
            print(f"  FAILED     {what}: {error}")
            problems.append(what)
            return None

    def fill(self, label, kind, path, item, wanted, old_description=None):
        """Fills the empty attributes of an existing item, replaces our old description and reports the rest that differ."""
        have = item["attributes"]
        empty = {}
        for key, value in wanted.items():
            if have.get(key) in (None, ""):
                empty[key] = value
            elif have[key] == value:
                print(f"  same       {label} {key}")
            elif key == "description" and hashlib.md5(have[key].encode()).hexdigest() == old_description:
                print(f"  OLD OURS   {label} {key}, to be replaced")
                empty[key] = value
            else:
                print(f"  KEPT YOURS {label} {key}: {have[key]!r}")
        if empty:
            self.change(f"{label} {', '.join(empty)}",
                        lambda: call("PATCH", f"{path}/{item['id']}", resource(kind, empty, item["id"])))


def sync_app(sync, app, want):
    print("\n== App information")
    infos = call("GET", f"/v1/apps/{app['id']}/appInfos", include=",".join(CATEGORY_LINKS))["data"]
    info = next((i for i in infos if i["attributes"].get("state") in EDITABLE), None)
    if not info:
        print("  Nothing editable, states:", [i["attributes"].get("state") for i in infos])
        problems.append("app information")
        return
    if linked(info, "primaryCategory"):
        print("  kept       category:", [linked(info, n)["id"] for n in CATEGORY_LINKS if linked(info, n)])
    else:
        ids = dict(zip(CATEGORY_LINKS, [want["primaryCategory"], *want["primarySubcategories"]]))
        sync.change(f"category {list(ids.values())}", lambda: call("PATCH", f"/v1/appInfos/{info['id']}", resource(
            "appInfos", None, info["id"], **{name: ref("appCategories", value) for name, value in ids.items()})))

    have = by_locale(f"/v1/appInfos/{info['id']}/appInfoLocalizations")
    print("  languages:", sorted(have))
    for locale, text in want["listing"].items():
        wanted = {**{key: text[key] for key in ("name", "subtitle")}, "privacyPolicyUrl": want["privacyPolicyUrl"]}
        if locale in have:
            sync.fill(locale, "appInfoLocalizations", "/v1/appInfoLocalizations", have[locale], wanted)
        else:
            sync.change(f"{locale} name, subtitle, privacy policy link", lambda: call("POST", "/v1/appInfoLocalizations", resource(
                "appInfoLocalizations", {"locale": locale, **wanted}, appInfo=ref("appInfos", info["id"]))))

    rating = find(f"/v1/appInfos/{info['id']}/ageRatingDeclaration")
    if rating:
        sync.fill("age rating", "ageRatingDeclarations", "/v1/ageRatingDeclarations", rating["data"], want["ageRating"])
        print("  age rating, not planned and empty:",
              [k for k, v in rating["data"]["attributes"].items() if v is None and k not in want["ageRating"]])


def sync_version(sync, app, want):
    print("\n== iPhone version page")
    versions = call("GET", f"/v1/apps/{app['id']}/appStoreVersions", include="build", **{"filter[platform]": "IOS"})["data"]
    for item in versions:
        have = item["attributes"]
        print(f"  version {have['versionString']}: {have.get('appVersionState')}, release {have.get('releaseType')},",
              f"copyright {'set' if have.get('copyright') else 'EMPTY'},",
              f"build {'chosen' if linked(item, 'build') else 'not chosen'}")
    version = next((v for v in versions if v["attributes"].get("appVersionState") in EDITABLE), None)
    if not version:
        print("  No editable version")
        problems.append("version page")
        return
    if version["attributes"]["versionString"] != want["version"]:
        sync.change(f"version number {want['version']}", lambda: call("PATCH", f"/v1/appStoreVersions/{version['id']}", resource(
            "appStoreVersions", {"versionString": want["version"]}, version["id"])))
    sync.fill("version", "appStoreVersions", "/v1/appStoreVersions", version, {"copyright": want["copyright"]})
    have = by_locale(f"/v1/appStoreVersions/{version['id']}/appStoreVersionLocalizations")
    print("  languages:", sorted(have))
    for locale, text in want["listing"].items():
        wanted = {**{key: text[key] for key in ("description", "keywords")}, "supportUrl": want["supportUrl"]}
        if locale in have:
            sync.fill(locale, "appStoreVersionLocalizations", "/v1/appStoreVersionLocalizations", have[locale], wanted,
                      want["descriptionReplacesMd5"].get(locale))
        else:
            sync.change(f"{locale} description, keywords, support link", lambda: call("POST", "/v1/appStoreVersionLocalizations", resource(
                "appStoreVersionLocalizations", {"locale": locale, **wanted},
                appStoreVersion=ref("appStoreVersions", version["id"]))))
    for locale, item in sorted(have.items()):
        if locale in want["screenshots"]:
            sync_screenshots(sync, locale, item, want["screenshots"][locale])
    detail = find(f"/v1/appStoreVersions/{version['id']}/appStoreReviewDetail")
    contact = detail["data"]["attributes"] if detail else {}
    print("  review contact:", {key: "set" if contact.get(key) else "EMPTY" for key in
                                ("contactFirstName", "contactLastName", "contactPhone", "contactEmail")})


def upload_picture(kind, path, api="v1", **links):
    """Reserves a place for the picture, sends its bytes and tells Apple that it is complete."""
    raw = path.read_bytes()
    made = call("POST", f"/{api}/{kind}", resource(kind, {"fileName": path.name, "fileSize": len(raw)}, **links))["data"]
    for op in made["attributes"]["uploadOperations"]:
        request = urllib.request.Request(op["url"], data=raw[op["offset"]:op["offset"] + op["length"]], method=op["method"],
                                         headers={h["name"]: h["value"] for h in op["requestHeaders"]})
        try:
            urllib.request.urlopen(request, timeout=120).close()
        except urllib.error.HTTPError as error:
            raise ApiError(error.code, "the picture upload was refused") from None
    done = {"uploaded": True}
    if api == "v1":  # version 2 takes no checksum
        done["sourceFileChecksum"] = hashlib.md5(raw).hexdigest()
    call("PATCH", f"/{api}/{kind}/{made['id']}", resource(kind, done, made["id"]))


def pictures_in(set_id):
    """Returns the file name and state of each picture, waiting up to three minutes while Apple checks them."""
    for attempt in range(19):
        items = [i["attributes"] for i in call("GET", f"/v1/appScreenshotSets/{set_id}/appScreenshots", limit=50)["data"]]
        states = [(i["fileName"], (i.get("assetDeliveryState") or {}).get("state")) for i in items]
        if all(state in ("COMPLETE", "FAILED") for _, state in states):
            break
        time.sleep(10)
    return states


def sync_screenshots(sync, locale, item, folders):
    path = f"/v1/appStoreVersionLocalizations/{item['id']}/appScreenshotSets"
    sets = {s["attributes"]["screenshotDisplayType"]: s for s in call("GET", path, limit=50)["data"]}
    print(f"  {locale} screenshot sizes in the store now:", sorted(sets) or "none")
    for display, folder in folders.items():
        label, files = f"{locale} {display}", sorted((STORE / folder).glob("*.jpg"))
        assert 1 <= len(files) <= 10, f"{folder} must hold 1 to 10 pictures"
        have = pictures_in(sets[display]["id"]) if display in sets else []
        if have:
            print(f"  kept       {label}: {have}")
            continue

        def upload():
            target = sets.get(display) or call("POST", "/v1/appScreenshotSets", resource(
                "appScreenshotSets", {"screenshotDisplayType": display},
                appStoreVersionLocalization=ref("appStoreVersionLocalizations", item["id"])))["data"]
            for file in files:
                upload_picture("appScreenshots", file, appScreenshotSet=ref("appScreenshotSets", target["id"]))
            return target

        target = sync.change(f"{label}: {len(files)} screenshots", upload)
        if target:
            have = pictures_in(target["id"])
            print(f"  read back  {label}: {have}")
            if [state for _, state in have] != ["COMPLETE"] * len(files):  # Apple may rename the files
                problems.append(f"{label} screenshots")


def set_price(iap, price):
    points = call("GET", f"/v2/inAppPurchases/{iap['id']}/pricePoints", limit=8000, **{"filter[territory]": "USA"})["data"]
    point = next((p for p in points if float(p["attributes"]["customerPrice"]) == float(price)), None)
    if not point:
        raise ApiError(0, f"Apple offers no ${price} price")
    new_price = ref("inAppPurchasePrices", "${price}")
    body = resource("inAppPurchasePriceSchedules", inAppPurchase=iap, baseTerritory=ref("territories", "USA"),
                    manualPrices=[new_price])
    body["included"] = [{**new_price, "attributes": {"startDate": None}, "relationships": {
        "inAppPurchaseV2": {"data": iap},
        "inAppPurchasePricePoint": {"data": ref("inAppPurchasePricePoints", point["id"])}}}]
    call("POST", "/v1/inAppPurchasePriceSchedules", body)


def current_price(iap):
    """Returns the base country and its prices, or None when no price was chosen."""
    schedule = find(f"/v2/inAppPurchases/{iap['id']}/iapPriceSchedule", include="baseTerritory")
    base = schedule and linked(schedule["data"], "baseTerritory")
    if not base:
        return None
    prices = find(f"/v1/inAppPurchasePriceSchedules/{schedule['data']['id']}/manualPrices",
                  include="inAppPurchasePricePoint", limit=200, **{"filter[territory]": base["id"]})
    if not prices:
        return None
    return base["id"], [i["attributes"]["customerPrice"] for i in prices.get("included", [])
                        if i["type"] == "inAppPurchasePricePoints"]


def sell_everywhere(iap):
    countries = call("GET", "/v1/territories", limit=200)["data"]
    call("POST", "/v1/inAppPurchaseAvailabilities", resource(
        "inAppPurchaseAvailabilities", {"availableInNewTerritories": True}, inAppPurchase=iap,
        availableTerritories=[ref("territories", c["id"]) for c in countries]))


def sync_app_id(sync, app, want):
    """The store returns no products to an app ID without the In-App Purchase capability, and Game Center needs its own."""
    print("\n== App ID")
    items = call("GET", "/v1/bundleIds", limit=200, **{"filter[identifier]": want["bundleId"]})["data"]
    item = next((i for i in items if i["attributes"]["identifier"] == want["bundleId"]), None)
    if not item:
        print(f"  {want['bundleId']} is not registered")
        return
    capabilities = call("GET", f"/v1/bundleIds/{item['id']}/bundleIdCapabilities")["data"]
    have = sorted(c["attributes"]["capabilityType"] for c in capabilities)
    print("  capabilities:", have)
    if "GAME_CENTER" not in have:
        sync.change("Game Center capability", lambda: call("POST", "/v1/bundleIdCapabilities", resource(
            "bundleIdCapabilities", {"capabilityType": "GAME_CENTER"}, bundleId=ref("bundleIds", item["id"]))))


def sync_game_center(sync, app, want):
    """Adds the leaderboard and the achievements as drafts. They go live only when a version with them is released."""
    print("\n== Game Center")
    games = json.loads((STORE / "achievements.json").read_text(encoding="utf-8"))
    detail = find(f"/v1/apps/{app['id']}/gameCenterDetail") or sync.change("Game Center for the app", lambda: call(
        "POST", "/v1/gameCenterDetails", resource("gameCenterDetails", app=ref("apps", app["id"]))))
    if not detail:
        print(f"  then 1 leaderboard and {len(games['achievements'])} achievements")
        return
    detail = ref("gameCenterDetails", detail["data"]["id"])
    path = f"/v1/gameCenterDetails/{detail['id']}"

    versions = call("GET", f"/v1/apps/{app['id']}/appStoreVersions", **{"filter[platform]": "IOS"})["data"]
    version = next((v for v in versions if v["attributes"].get("appVersionState") in EDITABLE), None)
    enabled = call("GET", f"{path}/gameCenterAppVersions", include="appStoreVersion", limit=50)["data"]
    mine = next((v for v in enabled if version and (linked(v, "appStoreVersion") or {}).get("id") == version["id"]), None)
    if mine and mine["attributes"].get("enabled"):
        print("  same       on for the version page")
    elif version:
        def enable():
            item = mine or call("POST", "/v1/gameCenterAppVersions", resource(
                "gameCenterAppVersions", appStoreVersion=ref("appStoreVersions", version["id"])))["data"]
            if not item["attributes"].get("enabled"):
                call("PATCH", f"/v1/gameCenterAppVersions/{item['id']}", resource("gameCenterAppVersions", {"enabled": True}, item["id"]))

        sync.change("on for the version page", enable)

    board = games["leaderboard"]
    sync_game_item(sync, detail, path, "gameCenterLeaderboards", board["id"], {
        "referenceName": board["reference"], "defaultFormatter": "INTEGER", "submissionType": "BEST_SCORE", "scoreSortType": "DESC",
    }, {locale: {"name": name} for locale, name in board["names"].items()}, None)
    for item in games["achievements"]:
        texts = {locale: {"name": t["name"], "beforeEarnedDescription": t["description"], "afterEarnedDescription": t["description"]}
                 for locale, t in item["texts"].items()}
        sync_game_item(sync, detail, path, "gameCenterAchievements", item["id"], {
            "referenceName": item["texts"]["en-US"]["name"], "points": item["points"], "showBeforeEarned": True, "repeatable": False,
        }, texts, STORE / item["image"])


def sync_game_item(sync, detail, path, kind, vendor_id, attributes, texts, picture):
    """Creates a leaderboard or an achievement, and adds the languages and pictures it lacks."""
    one = kind[:-1]  # gameCenterAchievement, gameCenterLeaderboard
    have = {i["attributes"]["vendorIdentifier"]: i for i in call("GET", f"{path}/{kind}V2", limit=200)["data"]}
    item = have.get(vendor_id)
    if not item:
        def create():
            first = ref(f"{one}Versions", "${first}")
            body = resource(kind, {**attributes, "vendorIdentifier": vendor_id}, gameCenterDetail=detail, versions=[first])
            return call("POST", f"/v2/{kind}", {**body, "included": [first]})

        made = sync.change(f"{vendor_id}, {len(texts)} languages", create)
        if not made:
            return
        item = made["data"]
    versions = call("GET", f"/v2/{kind}/{item['id']}/versions", limit=50)["data"]
    draft = next((v for v in versions if v["attributes"].get("state") == "PREPARE_FOR_SUBMISSION"), None)
    if not draft:
        print(f"  kept       {vendor_id}:", [v["attributes"].get("state") for v in versions])
        return
    locales = by_locale(f"/v2/{one}Versions/{draft['id']}/localizations")
    added = pictures = 0
    for locale, text in texts.items():
        found = locales.get(locale)
        if not found:
            made = sync.change(f"{vendor_id} {locale}", lambda: call("POST", f"/v2/{one}Localizations", resource(
                f"{one}Localizations", {"locale": locale, **text}, version=ref(f"{one}Versions", draft["id"]))))
            if not made:
                continue
            found = made["data"]
            added += 1
        if picture and not find(f"/v2/{one}Localizations/{found['id']}/image"):
            if sync.change(f"{vendor_id} {locale} picture", lambda: upload_picture(
                    f"{one}Images", picture, "v2", localization=ref(f"{one}Localizations", found["id"])) or True):
                pictures += 1
    print(f"  {vendor_id}: {len(locales) + added} languages, {pictures} new pictures")


def sync_purchases(sync, app, want):
    print("\n== In-app purchases")
    have = {i["attributes"]["productId"]: i for i in call("GET", f"/v1/apps/{app['id']}/inAppPurchasesV2", limit=200)["data"]}
    print("  in the store now:", sorted(have))
    for product in want["purchases"]:
        product_id, texts = product["productId"], product["localizations"]
        print(f"\n  -- {product_id}")
        item = have.get(product_id)
        if item:
            print(f"  state {item['attributes']['state']}, type {item['attributes']['inAppPurchaseType']}")
            if item["attributes"]["inAppPurchaseType"] != "CONSUMABLE":
                print("  WRONG TYPE, nothing filled")
                problems.append(f"{product_id} type")
                continue
            sync.fill("product", "inAppPurchases", "/v2/inAppPurchases", item, {"reviewNote": want["purchaseReviewNote"]})
        else:
            made = sync.change("new consumable product", lambda: call("POST", "/v2/inAppPurchases", resource(
                "inAppPurchases", {"name": texts["en-US"]["name"], "productId": product_id, "inAppPurchaseType": "CONSUMABLE",
                                   "reviewNote": want["purchaseReviewNote"]}, app=ref("apps", app["id"]))))
            if not made:
                continue
            item = made["data"]
        iap = ref("inAppPurchases", item["id"])
        path = f"/v2/inAppPurchases/{item['id']}"

        locales = by_locale(f"{path}/inAppPurchaseLocalizations")
        for locale, text in texts.items():
            if locale in locales:
                sync.fill(locale, "inAppPurchaseLocalizations", "/v1/inAppPurchaseLocalizations", locales[locale], text)
            else:
                sync.change(f"{locale} name, description", lambda: call("POST", "/v1/inAppPurchaseLocalizations", resource(
                    "inAppPurchaseLocalizations", {"locale": locale, **text}, inAppPurchaseV2=iap)))

        availability = find(f"{path}/inAppPurchaseAvailability")
        if availability:
            countries = call("GET", f"/v1/inAppPurchaseAvailabilities/{availability['data']['id']}/availableTerritories", limit=200)["data"]
            print(f"  kept       {len(countries)} countries:", " ".join(sorted(c["id"] for c in countries)))
        else:
            sync.change("all countries", lambda: sell_everywhere(iap))

        price = current_price(iap)
        if price:
            print(f"  kept       price {price}, planned USA {product['priceUSD']}")
        else:
            sync.change(f"price ${product['priceUSD']}", lambda: set_price(iap, product["priceUSD"]))

        kind = "inAppPurchaseAppStoreReviewScreenshots"
        picture = find(f"{path}/appStoreReviewScreenshot")
        old = picture["data"]["attributes"] if picture else {}
        if picture and old.get("sourceFileChecksum") != want["purchaseReviewScreenshotReplacesMd5"]:
            print(f"  kept       review screenshot, {old.get('fileSize')} bytes, MD5 {old.get('sourceFileChecksum')},", (old.get("assetDeliveryState") or {}).get("state"))
        else:
            def replace_picture():
                if picture:  # Apple holds one picture per product
                    call("DELETE", f"/v1/{kind}/{picture['data']['id']}")
                upload_picture(kind, STORE / want["purchaseReviewScreenshot"], inAppPurchaseV2=iap)

            sync.change(f"review screenshot, {'replacing the old one' if picture else 'none yet'}", replace_picture)


def check_limits(want):
    for locale, text in want["listing"].items():
        assert len(text["name"]) <= 30 and len(text["subtitle"]) <= 30, f"{locale} name or subtitle is over 30 characters"
        assert len(text["keywords"].encode()) <= 100, f"{locale} keywords are over 100 bytes"
        assert len(text["description"]) <= 4000, f"{locale} description is over 4000 characters"
    games = json.loads((STORE / "achievements.json").read_text(encoding="utf-8"))["achievements"]
    assert all(item["points"] <= 100 for item in games) and sum(item["points"] for item in games) <= 1000, "too many points"
    for product in want["purchases"]:
        for text in product["localizations"].values():
            assert len(text["name"]) <= 30 and len(text["description"]) <= 45, f"{product['productId']} text is too long"


def main():
    global TOKEN
    parser = argparse.ArgumentParser()
    parser.add_argument("--apply", action="store_true", help="fill in empty fields; without it nothing is changed")
    parser.add_argument("--check", action="store_true", help="only check the text lengths, without contacting Apple")
    args = parser.parse_args()
    want = json.loads((STORE / "app-store.json").read_text(encoding="utf-8"))
    check_limits(want)
    if args.check:
        return
    TOKEN = make_token()
    apps = call("GET", "/v1/apps", **{"filter[bundleId]": want["bundleId"]})["data"]
    app = next((a for a in apps if a["attributes"]["bundleId"] == want["bundleId"]), None)
    if not app:
        sys.exit(f"No app with the bundle ID {want['bundleId']}")
    have = app["attributes"]
    print(f"{have['name']}: main language {have['primaryLocale']}, content rights {have.get('contentRightsDeclaration') or 'EMPTY'}")
    sync = Sync(args.apply)
    for step in (sync_app, sync_version, sync_app_id, sync_game_center, sync_purchases):
        try:
            step(sync, app, want)
        except ApiError as error:
            print(f"  STOPPED {step.__name__}: {error}")
            problems.append(step.__name__)
    if problems:
        sys.exit("\nNot done: " + ", ".join(problems))


if __name__ == "__main__":
    main()
