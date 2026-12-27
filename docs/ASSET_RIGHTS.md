# Asset rights to check before release

The repository contains no licence or source note for the files below. "Identified as" comes from the comments in `ProceduralAudio.cs`, metadata inside the files, or the visible picture. It is not a legal opinion, and no owner has been confirmed.

For each file, record the source and licence, or replace the file.

## Audio (`Assets/Resources/Audio/Memes/`)

| File | Used for | Identified as | Evidence in the file |
|---|---|---|---|
| `bgm_maxwell.ogg` | Background music | Maxwell the Cat theme | None |
| `tier_0.wav` | Tier 1, Beluga | Beluga ping | None |
| `tier_1.wav` | Tier 2, Wi-Wi-Wi | "Wi-Wi-Wi" | None |
| `tier_2.wav` | Tier 3, Huh? Cat | "HUH?!" | None |
| `tier_3.wav` | Tier 4, OIIA Cat | "OIIA OIIA" | None |
| `tier_4.wav` | Tier 5, Pop Cat | Pop Cat, three pops made from `sfx_pop.wav` | Same recording as `sfx_pop.wav`, so the same missing licence |
| `tier_5.wav` | Tier 6, Happy Cat | "Happy Happy Happy" | **Tagged artist "Super Simple Songs", title "My Happy Song", 2020** |
| `tier_6.wav` | Tier 7, Scream Cat | Cat scream | None |
| `tier_7.wav` | Tier 8, Sus Brow | Vine Boom | **Tagged artist "VINE", title "BOOM", "converted by convert2mp3.net"** |
| `tier_8.wav` | Tier 9, Crying Cat | Sad Meow song | Has a copyright tag that holds only an ID (`38ba5d44…`) |
| `tier_9.wav` | Tier 10, Salad Smudge | "Monday Left Me Broken" | None |
| `tier_10.wav` | Tier 11, Gigachad Cat | GigaChad theme | None |
| `sfx_pop.wav` | Dropping a cat | Pop Cat | None |
| `sfx_bonk.wav` | Remove skill | Doge "BONK" | None |
| `sfx_boing.wav` | Shake skill | Cartoon boing | None |
| `sfx_explosion.wav` | Game-over blast | Bass-boosted Vine Boom | **Same "VINE" / convert2mp3.net tags as `tier_7.wav`** |
| `sfx_fail.wav` | Game over | Sad Meow song | Same copyright ID as `tier_8.wav` |
| `sfx_victory.wav` | Supernova, second chance | "Happy Happy Happy" | **Same "Super Simple Songs" tags as `tier_5.wav`** |

`tier_3`, `tier_7`, `tier_8`, `tier_9` and `tier_10` were re-exported from the same recordings, only louder. Their source, tags and missing licences are unchanged.

If a file is missing, the game falls back to generated sound for the music, pop, fail, explosion, victory and cat tiers. Bonk and boing fall back to the pop.

## Pictures, names and slogans

- `Assets/Resources/Art/MemeCats/tier_0.png` to `tier_10.png`: photos of known meme cats, with no source or licence note in the files. The owner confirmed on 26 December 2026 that they have permission to use the cat photos. `Assets/Resources/Art/Stickers/` holds cut-outs of the same photos and `Assets/Resources/Art/PausedCats/` holds sepia ones: replace all three together.
- `tier_4.png` (Pop Cat) and `tier_8.png` (Crying Cat), with their `Stickers/` and `PausedCats/` copies, were added on 27 December 2026 at the owner's choice, after the photo permission above. **No licence was found for either, so that permission does not cover them:**
  - Pop Cat: photo of the cat Oatmeal, owner @XavierBFB on Twitter, according to [Know Your Meme](https://knowyourmeme.com/memes/pop-cat).
  - Crying Cat: a 2014 edit of the "Serious Cat" photo, author unknown, according to [Know Your Meme](https://knowyourmeme.com/memes/crying-cat). The blue background was drawn for this game.
- "Pop Cat", "Crying Cat", "Smudge" and "Gigachad" are the names of known memes.
- `Assets/Resources/Art/app_icon.png` and `Assets/AppIcons/`: the app icon, cropped and enlarged from the meme photo in `tier_1.png`. It has the same missing licence, and it is also shown on the store pages.
- `Assets/Resources/Art/cat_mascot.png`: no source note. Confirm that you made it or may use it.

## Documented

- `Assets/Resources/Art/MenuKitten/`: CC0 1.0, see its `LICENSE.txt`.
- `Assets/Resources/Art/UI/icon_*.png`: rendered from [Phosphor Icons](https://github.com/phosphor-icons/core), MIT licence, copyright (c) 2023 Phosphor Icons. The licence notice must travel with the icons, but its text is not in the game yet.
- `Assets/Resources/Art/bg_cozy.png` and the other files in `Assets/Resources/Art/UI/`: generated for this game with a script, no outside material.
- `Rubik-Medium.ttf` and `Rubik-Bold.ttf` (static cuts of the Rubik variable font), `SofiaSansExtraCondensed-Black.ttf` (static cut of Sofia Sans Extra Condensed), `Fredoka.ttf`, `Comfortaa.ttf`: SIL Open Font License 1.1 according to their metadata. The licence must travel with the fonts, but its text is not in the repository yet.
