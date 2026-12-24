# Release checklist

## Needs the owner's answer
- [ ] **Privacy policy URL.** Publish `PRIVACY_POLICY.md` and set the address in `TelemetryService.PrivacyPolicyUrl`. It is still an `example.com` placeholder, so the Settings button opens a page that does not exist.
- [ ] **Support email.** Replace both `SUPPORT EMAIL NOT SET` markers in `PRIVACY_POLICY.md`. Google Play requires a contact email, and the App Store requires a support URL.
- [ ] **Asset rights.** Clear or replace every item in [ASSET_RIGHTS.md](ASSET_RIGHTS.md).
- [ ] **Cat names.** Several names do not match their pictures. For example, "Siamese" is a ginger cat and "Lion" appears to be a close-up of the same white cat as "Smudge".
- [ ] **Bundle ID.** The project uses `com.animalballs`. It cannot be changed after the first store release.

## Crash reporting and analytics
`TelemetryService.cs` has two TODOs and sends nothing today:
- `HandleUnityLog`: forward errors to Crashlytics or Sentry.
- `TrackEvent`: forward events to Firebase Analytics or GameAnalytics.

Until one is connected, crashes on players' phones can be seen only through the stores' own reports. Adding a service means updating the privacy policy and both stores' data declarations.

## Check in Unity
- [ ] `CatBalls → Run Self-Test` passes.
- [ ] Android vibration works on a real phone.
- [ ] What the built app sends over the network. `submitAnalytics` is on in `ProjectSettings.asset`, while Unity Analytics and crash reporting are off. Confirm that nothing is sent, so the privacy policy stays true.

## Version
The version is 0.1.0 with build number 5, set in both `ProjectSettings.asset` and `SatisfyRingsSetup.cs`. Raise the build number for every store upload. If a build with a higher number was ever uploaded, start above it.

## Google Play
- [ ] Create a Play Console account and the app.
- [ ] Create an upload keystore, keep a backup, and add four GitHub secrets: `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`. Never commit the keystore.
- [ ] Run **Actions → CatBalls Android App Bundle**. It checks the version, target API level and vibration permission. Without the secrets, the bundle has only a debug signature and Google Play will not accept it.
- [ ] Fill in the data safety form, content rating and target audience.
- [ ] Add the listing text, icon, feature graphic and phone screenshots.

## App Store
- [ ] Join the Apple Developer Program and create the app with bundle ID `com.animalballs`.
- [ ] Sign and upload the build. GitHub makes only an unsigned `.ipa`, which the App Store does not accept. Signing needs your Apple team ID and an App Store Connect API key.
- [ ] Fill in the privacy details, age rating, export compliance and support URL.
- [ ] Add the listing text and iPhone screenshots. The project also targets iPad, so iPad screenshots are needed too, unless you limit it to iPhone.
