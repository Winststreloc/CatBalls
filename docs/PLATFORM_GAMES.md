# Game Center and Google Play Games

The game sends achievements and the endless mode best score to the phone's own game service. They work beside the Unity leaderboard ([LEADERBOARD.md](LEADERBOARD.md)), which ranks iPhone and Android players together.

- The best score goes there only for players who agreed to the leaderboard after its question named these services (`MaySharePlatformScore`). Someone who joined in build 12 or earlier has to delete their online score and join again. Achievements go there for everyone who is signed in to the service.
- The trophy button in the main menu opens the achievements. It is hidden where the service is off.
- Both services keep results earned offline. The game sends everything again after each launch, so a player who signs in later gets what they earned before.
- "Reset progress" and "Delete my online score" change nothing in these services.

| ID in the App Store | Title | Earned by | Points |
|---|---|---|---|
| `first_merge` | First Purr | the first merge | 10 |
| `tier_4` | Pop Pop Pop | Pop Cat | 20 |
| `tier_7` | Suspicious Brow | Sus Brow | 50 |
| `tier_10` | Absolute Gigachad | Gigachad Cat | 100 |
| `supernova` | Supernova | two Gigachad Cats | 100 |
| `score_1000` | Warming Up | 1,000 points in one game | 20 |
| `score_10000` | Cat Boss | 10,000 points | 50 |
| `score_30000` | Legend of the Pile | 30,000 points | 100 |
| `merges_1000` | One Thousand Hugs | 1,000 merges in total | 60 |
| `all_kittens` | Full House | all seven companions | 80 |

Texts, points and pictures are in `store/achievements.json` and `store/achievements/`. The rules are in `AchievementCatalog` (`PlatformGames.cs`). An achievement cannot be removed from the App Store after a version with it is released, and its ID never changes.

## Apple
**Actions → CatBalls App Store data** with `apply` turns Game Center on for the app ID and the version page, and adds the leaderboard `endless_best_v1` and the achievements as drafts. It only adds what is missing. Before the public release, add the leaderboard and the achievements to the version you submit for review.

## Google: owner's steps
Google has no API for creating the project, so this part is done by hand in [Play Console](https://play.google.com/console).

1. Open CatBalls, then **Grow users → Play Games Services → Setup and management → Configuration**. Choose that the game does not use Google APIs yet, and create the project.
2. In **Credentials**, configure the OAuth consent screen in Google Cloud (external, scopes `games` and `games_lite`) and publish it.
3. Add a credential of type **Android** with the package `com.cats.balls` and the SHA-1 of the **app signing key**, from **Test and release → Setup → App signing**. Do not use the upload key: players get builds signed by Google.
4. In **Edit properties**, add the translation Russian (ru-RU).
5. In **Leaderboards**, add one named exactly `Endless Best`: numeric, larger is better.
6. In **Achievements → Import achievements**, upload the zip made by `.github/scripts/google_play_achievements.py`.
7. In **Testers**, add the release track of the closed test, or the testers' addresses. Without this nobody can sign in before the project is published.
8. In **Configuration → Get resources**, copy the Android XML into `Assets/Plugins/Android/PlayGames.androidlib/src/main/res/values/games-ids.xml`. The self-test checks that every name is there.
