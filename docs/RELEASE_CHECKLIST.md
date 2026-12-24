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
- [ ] `CatBalls → Run Self-Test`. From reading the code, "Each merge tier has its own kitten design" should fail, because tiers 8 and 10 both use `CatBreed.Persian`.
- [ ] Android vibration on a real phone. The repository has no `AndroidManifest.xml` and no visible request for the `VIBRATE` permission, and `HapticService` hides the resulting error.
- [ ] Android target API level. The project uses "highest installed"; Google Play requires API 36 or higher for new apps since 31 August 2026.
- [ ] Android App Bundle. The `CatBalls → Build Android APK` menu makes only an `.apk`; build an `.aab` for Google Play.
- [ ] What the built app sends over the network. `submitAnalytics` is on in `ProjectSettings.asset`, while Unity Analytics and crash reporting are off. Confirm that nothing is sent, so the privacy policy stays true.
- [ ] Signing and store screenshots.
