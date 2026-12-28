# In-app purchases

The game sells four consumable products through Unity IAP (`com.unity.purchasing`). Create them in both stores with exactly these product ids. An id cannot be reused after it is deleted.

| Product id | Type | Gives | Price |
| --- | --- | --- | --- |
| `boost_remove_5` | Consumable | 5 Remove | $0.99 |
| `boost_shake_5` | Consumable | 5 Shake | $0.99 |
| `boost_second_chance_3` | Consumable | 3 Second Chance | $1.99 |
| `boost_bundle` | Consumable | 5 Remove, 5 Shake, 3 Second Chance | $2.99 |

The price lives only in the stores. The shop shows the localized price the store returns, so a price change needs no new build. What each pack gives is in `BoostCatalog.cs`.

## Owner's steps
- [ ] **App Store Connect:** accept the Paid Apps agreement and fill in the bank and tax details. Until then the store returns no products. Then add the four products as Consumable under the app's In-App Purchases and submit them together with the first version that has the shop.
- [ ] **Google Play Console:** set up a payments profile, upload a build that has the shop to a testing track, then add and activate the four products under one-time products.
- [ ] **Test purchase:** buy each pack with an App Store sandbox account and a Google Play license tester. Check that the boosts arrive once and are still there after a restart.

## When the shop shows no prices
- **"Check your connection"**: the phone is offline, or the store itself could not be reached.
- **"No boosts to sell right now"**: the phone is online, but the store returned none of the products. On iPhone, check in App Store Connect that **Business** shows the Paid Apps agreement, the bank account and the tax forms as Active. Apple lists the other causes in [TN3186](https://developer.apple.com/documentation/technotes/tn3186-troubleshooting-in-app-purchases-availability-in-the-sandbox).
- The **CatBalls App Store data** workflow, run with `apply` off, shows the products' state, countries and prices and the app ID's capabilities. It cannot show the agreement.

## How it behaves
- A purchase is saved on the phone first and confirmed to the store second. If the game closes in between, the store delivers the order again and it is added only once.
- Bought boosts are kept apart from free charges, and "Reset progress" keeps them.
- Boosts are stored only on the phone, so deleting the game or changing phones loses unused ones. Keeping them would need player accounts and a server.
- Purchases are not checked on a server, so a modified copy of the game could give itself boosts.
