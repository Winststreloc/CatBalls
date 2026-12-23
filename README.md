# Satisfy Rings (Unity • iOS & Android)

Интерактивная игра-залипалка для iOS и Android: прыгающий шарик, вращающиеся неоновые кольца, пробивание рывком, процедурная музыка и тактильная отдача (Taptic Engine на iOS).

## Как открыть и запустить в Unity
1. Открой **Unity Hub → Projects → Add → Add project from disk**.
2. Выбери папку `/home/arseny/RiderProjects/SatisfyRings`.
3. Если Unity Hub предложит выбрать установленную версию редактора — выбери свою **Unity 6 LTS** (совместимо и с 2022.3 LTS).
4. После открытия нажми **Play (▶)** (в окне Game удобно выбрать разрешение **Portrait / 9:16** или **Simulator → iPhone**).
5. Дополнительно: в верхнем меню Unity есть **`SatisfyRings → Setup Mobile Settings (iOS & Android)`** — в один клик выставит портретную ориентацию и Bundle ID.

## Управление
- **Свайп / перетаскивание мышкой (или стрелки A/D):** вращать кольца.
- **Быстрый тап / клик (или Space):** рывок-пробой шарика (проламывает твёрдые и даже опасные дуги в коротком окне неуязвимости).
- **Уровни 1–2:** вращение колец.
- **Уровни 3–4:** пробой рывком + растущий шарик.
- **Уровни 5–10 + Бесконечный дзен:** смешанное управление (вращение + пробой + красные опасные дуги + жёлтые хрупкие сектора).

## Архитектура под новые залипалки
- `Assets/Scripts/Core/` — `GameBootstrap`, `GameManager`, `ProceduralAudio`, `HapticService`, `ProceduralSprites`, `CameraJuice`.
- `Assets/Scripts/RingBreaker/` — `LevelConfig`, `RingBreakerGame`, `RingController`, `RingArc`, `BallController`.
- `Assets/Scripts/UI/` — `GameUI` (хаб мини-игр, выбор уровней, HUD).
- `Assets/Plugins/iOS/HapticsBridge.mm` — нативный мост к `UIImpactFeedbackGenerator` / `UINotificationFeedbackGenerator`.
