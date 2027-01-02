# Online leaderboard

One ranking of endless mode best scores for iPhone and Android, stored in Unity Leaderboards.

## Setup in the Unity Dashboard (owner, once)
1. Open [cloud.unity.com](https://cloud.unity.com) and select this game's project. The leaderboard uses the project ID already saved in `ProjectSettings.asset` (Project Settings > Services shows it).
2. Go to **Development > Products > Leaderboards > Overview** and pick the **production** environment.
3. Select **Add Leaderboard** and enter:
   - **ID:** `endless_best_v1` (exactly this)
   - **Sort Order:** high to low
   - **Update Strategy:** latest score. "Best score" would break deleting, because the game deletes a score by overwriting it with zero.
   - No buckets, scheduled resets or tiers.

Until this board exists, the leaderboard screen says it cannot be reached.

## How it works
- The game asks once, on the first launch. Nothing is sent before the player agrees. Agreeing creates an anonymous Unity player with a random cat nickname.
- Players can change the nickname on the leaderboard screen by picking two words from the lists in `CatNickname`. They cannot type a name. Typed names would be user-generated content, for which [Apple](https://developer.apple.com/app-store/review/guidelines/) (guideline 1.2) asks for a filter, reporting, blocking and contact details, and [Google Play](https://support.google.com/googleplay/android-developer/answer/9876937) for terms, reporting and moderation. Unity does not filter names. Add those before allowing free text, and update the age rating and Data safety answers.
- Players who decline, or later delete their online score, are not asked again. The game contacts the leaderboard only if they tap Join on its screen.
- `LeaderboardService` decides what to send.
- The main menu shows the top three. Players who declined or left see empty places and the word Join.
- The last loaded ranking is kept in the save and shown at once while a fresh one loads, or when there is no connection.
- Scores earned offline are sent the next time the main menu or leaderboard opens, or a game ends.
- Best scores from before this feature are not sent, because they were earned under other point rules.
- **When a released version changes how endless points are earned**, raise `LeaderboardService.ScoreRulesVersion` and create the matching board (`endless_best_v2` and so on). Exception: the harder endless mode in 0.1.0 stays on `endless_best_v1`, by the owner's decision.

## Limits
- The score comes from the phone, so a determined cheater can send a false one. Remove such entries in the dashboard.
- "Delete my online score" in Settings, shown only to players who take part, sets the score to zero, replaces the nickname with `DeletedPlayer` and deletes the anonymous player. The empty row is hidden in the game; only the owner can remove it completely, in the dashboard.
- Uninstalling the game loses access to the anonymous player, so the score stays online unless it was deleted first.

## Privacy and store forms
Unity receives the score, the nickname, a Unity player ID and the IP address. The player ID is linked to the score. See [Unity's privacy overview](https://docs.unity.com/en-us/leaderboards/privacy-and-consent/overview).
