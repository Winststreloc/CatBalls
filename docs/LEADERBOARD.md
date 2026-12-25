# Online leaderboard

One ranking of endless mode best scores for iPhone and Android, stored in Unity Leaderboards.

## Setup in the Unity Dashboard (owner, once)
1. Open [cloud.unity.com](https://cloud.unity.com) and select this game's project. The leaderboard uses the project ID already saved in `ProjectSettings.asset` (Project Settings > Services shows it).
2. Go to **Development > Products > Leaderboards > Overview** and pick the **production** environment.
3. Select **Add Leaderboard** and enter:
   - **ID:** `endless_best_v2` (exactly this)
   - **Sort Order:** high to low
   - **Update Strategy:** latest score. "Best score" would break deleting, because the game deletes a score by overwriting it with zero.
   - No buckets, scheduled resets or tiers.

Until this board exists, the leaderboard screen says it cannot be reached.

## How it works
- Nothing is sent until the player opens the leaderboard and taps Join. Joining creates an anonymous Unity player and a random cat nickname. Players cannot type a name.
- `LeaderboardService` decides what to send.
- The main menu shows the top three. It loads them only for players who joined; everyone else sees empty places and a Join button.
- Scores earned offline are sent the next time the main menu or leaderboard opens, or a game ends.
- Best scores from before this feature are not sent, because they were earned under other point rules.
- **When a released version changes how endless points are earned**, raise `LeaderboardService.ScoreRulesVersion` and create the matching board (`endless_best_v3` and so on). Version 2 came with the harder endless mode; `endless_best_v1` holds scores from the easier one.

## Limits
- The score comes from the phone, so a determined cheater can send a false one. Remove such entries in the dashboard.
- "Delete my online score" sets the score to zero, replaces the nickname with `DeletedPlayer` and deletes the anonymous player. The empty row is hidden in the game; only the owner can remove it completely, in the dashboard.
- Uninstalling the game loses access to the anonymous player, so the score stays online unless it was deleted first.

## Privacy and store forms
Unity receives the score, the random nickname, a Unity player ID and the IP address. The player ID is linked to the score. See [Unity's privacy overview](https://docs.unity.com/en-us/leaderboards/privacy-and-consent/overview).
