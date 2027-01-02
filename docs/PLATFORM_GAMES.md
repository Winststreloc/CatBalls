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

## Google
The Play Games Services project is 54339593656, in [Play Console](https://play.google.com/console) under **Grow users → Play Games Services → Setup and management**. Its Android credential must use the SHA-1 of the **app signing key**, not of the upload key: players get builds signed by Google.

**Actions → CatBalls Google Play data** with `play_games` shows what is missing. With `apply` as well, it adds the leaderboard and the achievements as drafts and prints the text for `Assets/Plugins/Android/PlayGames.androidlib/src/main/res/values/games-ids.xml`. It never publishes. The self-test checks that the file has every name.

Left to do by hand, because Google has no API for it:
- [ ] **Configuration → Edit properties:** add the translation Russian (ru-RU), then run the job with `apply` again. Until then the texts are only in English.
- [ ] **Achievements:** add the pictures from `store/achievements/`, made 512 pixels wide, before publishing the project.
- [ ] Publish the project before the public release. Until then only its testers can sign in.
