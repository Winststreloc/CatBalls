# Release checklist

## Needs the owner's answer
- [x] **Privacy policy URL.** [PRIVACY_POLICY.md](https://github.com/Winststreloc/CatBalls/blob/main/docs/PRIVACY_POLICY.md) on GitHub. The game opens it from build 10 on; build 9 and older still have the placeholder.
- [x] **Support.** goloologo@gmail.com and [SUPPORT.md](https://github.com/Winststreloc/CatBalls/blob/main/docs/SUPPORT.md).
- [ ] **Asset rights.** Clear or replace every item in [ASSET_RIGHTS.md](ASSET_RIGHTS.md).
- [ ] **Cat names.** Several names do not match their pictures. For example, "Siamese" is a ginger cat.
- [ ] **Leaderboard.** Create the board `endless_best_v1` in the Unity Dashboard by following [LEADERBOARD.md](LEADERBOARD.md). Until then the leaderboard screen says it cannot be reached. Do not change the Unity cloud project ID in `ProjectSettings.asset`.
- [x] **Bundle ID.** `com.cats.balls`, as registered in App Store Connect. Android uses the same ID. It cannot be changed after the first upload.

## Crash reporting and analytics
`TelemetryService.cs` has two TODOs and sends nothing today:
- `HandleUnityLog`: forward errors to Crashlytics or Sentry.
- `TrackEvent`: forward events to Firebase Analytics or GameAnalytics.

Until one is connected, crashes on players' phones can be seen only through the stores' own reports. Adding a service means updating the privacy policy and both stores' data declarations.

## Check in Unity
- [ ] `CatBalls → Run Self-Test` passes.
- [ ] Android vibration works on a real phone.

## Store data forms
These answers cover paid boosts and the leaderboard. They come from Unity's documentation and the game's code, not from watching the game's network traffic, so check them against the final build.

**Google Play, Data safety** ([Unity's table](https://docs.unity.com/en-us/iap/privacy-and-consent/google-play-data-safety)). All of it is collected, not shared, encrypted in transit and required. The purposes are app functionality and analytics, except crash logs, which are analytics only.
- Approximate location (processed ephemerally)
- User IDs
- Purchase history
- Crash logs, diagnostics and other app performance data
- Device or other IDs

The leaderboard adds these, only after the player agrees on the first launch or taps Join, so they are optional ([Leaderboards](https://docs.unity.com/en-us/leaderboards/privacy-and-consent/google-play-data-safety), [Authentication](https://docs.unity.com/ugs/manual/authentication/manual/google-data-safety)):
- User IDs and approximate location, for app functionality. Unity's tables mark the user ID as shared with Unity and its vendors, unlike the purchase table. Google does not count a transfer to a service provider as sharing, so decide which answer fits.
- The best score. Unity's tables do not list it; "Other actions" under App activity looks closest.

Nicknames are built from ready-made words, so the game has no user-generated content to declare. Revisit this if players ever get to type names.

For data deletion, players can delete the online score in the game's Settings. For purchase data, players have to contact you.

**App Store, App Privacy** ([Unity's privacy manifest](https://docs.unity.com/en-us/iap/privacy-and-consent/apple-privacy-manifest)). All of it is linked to the user and none is used for tracking.
- Purchase History, User ID, Device ID, Product Interaction: analytics and app functionality
- Other Diagnostic Data, Other Usage Data: analytics

The leaderboard adds User ID and Coarse Location for app functionality ([Unity's manifest](https://docs.unity.com/ugs/en-us/manual/leaderboards/manual/privacy/apple-privacy-survey)). The best score fits Gameplay Content best; this is our reading, not Unity's.

Game Center and Google Play Games need no new answers in Google's form: [Google's list](https://developer.android.com/games/pgs/data-collection) (player identity, scores, achievements, diagnostics, analytics) fits the types already declared. Apple's own services are not data that we collect, and the best score is already declared as Gameplay Content. This is our reading, so check it before the release.

The first-launch question is the consent that Apple's [guideline 5.1.1(ii)](https://developer.apple.com/app-store/review/guidelines/) asks for. Keep it if the leaderboard screens change.

Declare in-app purchases in both stores, and create the four products by following [IN_APP_PURCHASES.md](IN_APP_PURCHASES.md).

## Game Center and Google Play Games
- [ ] Follow the owner's steps in [PLATFORM_GAMES.md](PLATFORM_GAMES.md). Until then Google Play Games is off.
- [ ] Before the public release, add the leaderboard and achievements to the App Store version, and publish the Play Games Services project in Play Console.

## Version
The version is 0.1.0 with build number 12, set in both `ProjectSettings.asset` and `SatisfyRingsSetup.cs`. Raise the build number for every store upload. If a build with a higher number was ever uploaded, start above it.

Test uploads (Google Play internal testing and TestFlight) can start before everything above is finished. The public release cannot.

## Google Play
- [ ] Create the app in Play Console.
- [ ] Create an upload key on your computer and keep a backup of the file and its password:

      keytool -genkeypair -v -keystore catballs-upload.keystore -alias upload -keyalg RSA -keysize 2048 -validity 10000
      base64 -w0 catballs-upload.keystore > catballs-upload.txt

- [ ] Add these GitHub secrets. Never commit the key.

  | Secret | Value |
  |---|---|
  | `ANDROID_KEYSTORE_BASE64` | everything in `catballs-upload.txt` |
  | `ANDROID_KEYSTORE_PASS` | the password you chose |
  | `ANDROID_KEYALIAS_NAME` | `upload` |
  | `ANDROID_KEYALIAS_PASS` | the same password |

- [ ] Run **Actions → CatBalls Android App Bundle**, and choose the testing track to put it on (`alpha` is closed testing). With `none`, you can download the `.aab` and upload it in Play Console yourself. Without the secrets the bundle has only a debug signature and Google Play will not accept it.
- [ ] If the account is personal and was created after 13 November 2023, run a closed test with at least 12 testers for 14 days in a row. Google requires it before a public release.
- [x] The four boosts, added by **Actions → CatBalls Google Play data**. The job never releases a build.
- [x] Listing text (English and Russian), contact details and icon from `store/google-play.json`, filled in by the same job. Google sends the listing for review whenever the job saves it.
- [x] Data safety form, sent by the same job from `store/google-play-data-safety.csv`. The answers follow [Store data forms](#store-data-forms); change both together.
- [ ] Fill in the rest of App content in Play Console (Google has no API for it): privacy policy link, sign-in details, ads, content rating, target audience, government apps, financial features, health and trader status. Also choose the category.
- [x] Feature graphic and phone screenshots (English and Russian) from `store/screenshots/google-play/`. The same job uploads them where the store has none.

## App Store
- [x] Register the bundle ID and create the app in App Store Connect.
- [ ] Create a team API key: Users and Access → Integrations → App Store Connect API → Team Keys. It needs the **Admin** role, because Apple's automatic signing refuses lower roles. The `.p8` file can be downloaded only once.
- [ ] Add these GitHub secrets.

  | Secret | Value |
  |---|---|
  | `APPLE_TEAM_ID` | Team ID, from the Membership page of the developer account |
  | `ASC_KEY_ID` | Key ID, shown next to the key |
  | `ASC_ISSUER_ID` | Issuer ID, shown above the list of keys |
  | `ASC_KEY_P8` | the whole text of the `.p8` file, including the BEGIN and END lines |

- [ ] Run **Actions → CatBalls iOS upload to TestFlight**. It signs and uploads the build but does not submit it for review.
- [x] Listing text (English and Russian), category, age rating and the four boosts, filled in from `store/app-store.json` by **Actions → CatBalls App Store data**. The job fills only empty fields, so change a filled one in App Store Connect. It never submits for review.
- [ ] Fill in the privacy details (Apple has no API for them), content rights and review contact.
- [x] **Encryption question.** From build 8 on, `IosExportCompliance.cs` answers it with "no non-exempt encryption". The game only makes HTTPS requests, and [Unity says](https://docs.unity.com/en-us/engine/6000.7/manual/platform-specific/iphone/ios-building-and-delivering/ios-encryption-export-regulations) its iOS player uses no non-exempt encryption. Review this before adding a package or code that encrypts data itself.
- [x] iPhone and iPad screenshots (English and Russian) from `store/screenshots/`, uploaded by the same job where the store has none. Leaderboard names, scores and boost prices in them are samples typed in for the pictures. The iPad set has no menu picture, because it was taken before the iPad menu was fixed.
