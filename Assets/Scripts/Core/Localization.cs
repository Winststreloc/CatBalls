using System;
using UnityEngine;

namespace SatisfyRings.Core
{
    public enum AppLanguage
    {
        English,
        German,
        French,
        Spanish,
        Italian,
        Portuguese,
        Russian
    }

    /// <summary>
    /// European + Russian localization service (EN, DE, FR, ES, IT, PT, RU).
    /// Instant live switching; defaults to English for EU/global release.
    /// </summary>
#if UNITY_6000_4_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Localization
    {
        public static AppLanguage Current
        {
            get => SaveService.Data.Language switch
            {
                "de" => AppLanguage.German,
                "fr" => AppLanguage.French,
                "es" => AppLanguage.Spanish,
                "it" => AppLanguage.Italian,
                "pt" => AppLanguage.Portuguese,
                "ru" => AppLanguage.Russian,
                _ => AppLanguage.English
            };
            set
            {
                SaveService.Data.Language = value switch
                {
                    AppLanguage.German => "de",
                    AppLanguage.French => "fr",
                    AppLanguage.Spanish => "es",
                    AppLanguage.Italian => "it",
                    AppLanguage.Portuguese => "pt",
                    AppLanguage.Russian => "ru",
                    _ => "en"
                };
                SaveService.MarkDirty();
                SaveService.FlushImmediate();
                OnLanguageChanged?.Invoke(value);
            }
        }

        public static event Action<AppLanguage> OnLanguageChanged;

        public static bool IsEnglish => Current == AppLanguage.English;
        public static bool IsRussian => Current == AppLanguage.Russian;

        public static void CycleLanguage()
        {
            int next = ((int)Current + 1) % 7;
            Current = (AppLanguage)next;
        }

        public static void ToggleLanguage() => CycleLanguage();

        public static string LanguageDisplayName => Current switch
        {
            AppLanguage.German => "Deutsch (DE)",
            AppLanguage.French => "Français (FR)",
            AppLanguage.Spanish => "Español (ES)",
            AppLanguage.Italian => "Italiano (IT)",
            AppLanguage.Portuguese => "Português (PT)",
            AppLanguage.Russian => "Русский (RU)",
            _ => "English (EN)"
        };

        /// <summary>
        /// Convenience lookup across all 7 languages (falls back to EN for EU languages if unspecified).
        /// </summary>
        public static string L(string en, string de, string fr, string es, string it, string pt, string ru) => Current switch
        {
            AppLanguage.German => de,
            AppLanguage.French => fr,
            AppLanguage.Spanish => es,
            AppLanguage.Italian => it,
            AppLanguage.Portuguese => pt,
            AppLanguage.Russian => ru,
            _ => en
        };

        // Legacy RU/EN helper kept for compatibility; new code should use L(...) or the helpers below.
        public static string T(string ru, string en) => IsRussian ? ru : en;

        // --- Common UI Strings ---
        public static string Subtitle => L(
            "Meme cats merge puzzle", "Meme-Katzen Merge-Puzzle", "Puzzle fusion de chats mèmes", "Puzzle de gatos meme", "Puzzle di gatti meme", "Puzzle de gatos meme", "Мемные коты с шарами");

        public static string Play => L("PLAY", "SPIELEN", "JOUER", "JUGAR", "GIOCA", "JOGAR", "ИГРАТЬ");
        public static string MyCompanions => L(
            "MY KITTENS", "MEINE KÄTZCHEN", "MES CHATONS", "MIS GATITOS", "I MIEI GATTINI", "MEUS GATINHOS", "МОИ КОТЯТА");
        public static string UnlockCompanion(int cost) => L(
            $"UNLOCK · {cost} paws", $"FREISCHALTEN · {cost} Pfoten", $"DÉBLOQUER · {cost} pattes",
            $"DESBLOQUEAR · {cost} patas", $"SBLOCCA · {cost} zampe", $"DESBLOQUEAR · {cost} patas", $"ОТКРЫТЬ · {cost} лап.");
        public static string UpgradeCompanion(int cost) => L(
            $"UPGRADE · {cost} paws", $"VERBESSERN · {cost} Pfoten", $"AMÉLIORER · {cost} pattes",
            $"MEJORAR · {cost} patas", $"POTENZIA · {cost} zampe", $"MELHORAR · {cost} patas", $"УЛУЧШИТЬ · {cost} лап.");
        public static string CompanionStats(int level, int bonus) => L(
            $"Level {level} · +{bonus}% merge points in Endless",
            $"Stufe {level} · +{bonus}% Fusionspunkte im Endlosmodus",
            $"Niv. {level} · +{bonus}% de points de fusion en mode infini",
            $"Nivel {level} · +{bonus}% de puntos de fusión en modo infinito",
            $"Liv. {level} · +{bonus}% punti fusione in modalità infinita",
            $"Nível {level} · +{bonus}% de pontos de fusão no modo infinito",
            $"Уровень {level} · +{bonus}% к очкам за слияния в бесконечном режиме");
        public static string Levels => L("LEVELS", "LEVEL", "NIVEAUX", "NIVELES", "LIVELLI", "NÍVEIS", "УРОВНИ");
        public static string Back => L("← BACK", "← ZURÜCK", "← RETOUR", "← ATRÁS", "← INDIETRO", "← VOLTAR", "← НАЗАД");
        public static string Pause => L("PAUSED", "PAUSE", "PAUSE", "PAUSA", "PAUSA", "PAUSA", "ПАУЗА");
        public static string Resume => L("RESUME", "WEITER", "REPRENDRE", "CONTINUAR", "RIPRENDI", "CONTINUAR", "ПРОДОЛЖИТЬ");
        public static string Restart => L("RESTART", "NEUSTART", "RECOMMENCER", "REINICIAR", "RICOMINCIA", "REINICIAR", "ЗАНОВО");
        public static string Settings => L("SETTINGS", "OPTIONEN", "OPTIONS", "AJUSTES", "OPZIONI", "AJUSTES", "НАСТРОЙКИ");
        public static string MainMenu => L("MAIN MENU", "HAUPTMENÜ", "MENU", "MENÚ", "MENU", "MENU", "В МЕНЮ");
        public static string Shake => L("SHAKE", "SCHÜTTELN", "SECOUER", "AGITAR", "SCUOTI", "AGITAR", "ВСТРЯСКА");
        public static string Paw => L("PAW", "PFOTE", "PATTE", "PATA", "ZAMPA", "PATA", "ЛАПКА");
        public static string Upgrades => L("UPGRADES", "UPGRADES", "AMÉLIORATIONS", "MEJORAS", "POTENZIAMENTI", "MELHORIAS", "ПРОКАЧКА НАВЫКОВ");
        public static string Selected => L("✓ ACTIVE", "✓ AKTIV", "✓ ACTIF", "✓ ACTIVO", "✓ ATTIVO", "✓ ATIVO", "✓ ВЫБРАН");
        public static string Select => L("SELECT", "WÄHLEN", "CHOISIR", "ELEGIR", "SCEGLI", "ESCOLHER", "ВЫБРАТЬ");
        public static string Max => L("MAX", "MAX", "MAX", "MÁX", "MAX", "MÁX", "МАКС");
        // --- Leaderboard ---
        public static string Leaderboard => L("LEADERBOARD", "BESTENLISTE", "CLASSEMENT", "CLASIFICACIÓN", "CLASSIFICA", "CLASSIFICAÇÃO", "ТАБЛИЦА ЛИДЕРОВ");
        public static string LeaderboardJoin => L("JOIN", "MITMACHEN", "PARTICIPER", "PARTICIPAR", "PARTECIPA", "PARTICIPAR", "УЧАСТВОВАТЬ");
        public static string LeaderboardJoinInfo => L(
            "Compare your Endless best with other players. They will see your score and a random cat nickname.",
            "Vergleiche deinen Endlos-Rekord mit anderen. Sie sehen deine Punkte und einen zufälligen Katzennamen.",
            "Compare ton record du mode infini avec les autres. Ils verront ton score et un pseudo de chat aléatoire.",
            "Compara tu récord del modo infinito con otros jugadores. Verán tus puntos y un apodo gatuno aleatorio.",
            "Confronta il tuo record infinito con gli altri. Vedranno i tuoi punti e un nome da gatto casuale.",
            "Compare seu recorde do modo infinito com outros jogadores. Eles verão seus pontos e um apelido de gato aleatório.",
            "Сравните свой рекорд бесконечного режима с другими игроками. Они увидят ваши очки и случайное кошачье имя.");
        public static string LeaderboardLoading => L("Loading…", "Lädt…", "Chargement…", "Cargando…", "Caricamento…", "Carregando…", "Загрузка…");
        public static string LeaderboardOffline => L(
            "Can't reach the leaderboard. Check your internet and try again.",
            "Bestenliste nicht erreichbar. Prüfe dein Internet und versuche es erneut.",
            "Classement inaccessible. Vérifie ta connexion et réessaie.",
            "No se puede abrir la clasificación. Revisa tu conexión e inténtalo de nuevo.",
            "Classifica non raggiungibile. Controlla la connessione e riprova.",
            "Não foi possível abrir a classificação. Verifique a internet e tente de novo.",
            "Не удалось открыть таблицу. Проверьте интернет и попробуйте снова.");
        public static string LeaderboardEmpty => L(
            "No scores yet. Play Endless to be the first!",
            "Noch keine Punkte. Spiel Endlos und sei Erster!",
            "Aucun score. Joue en mode infini pour être en tête !",
            "Aún no hay puntos. ¡Juega al modo infinito y sé el primero!",
            "Ancora nessun punteggio. Gioca all'infinito e sii il primo!",
            "Ainda não há pontos. Jogue o modo infinito e seja o primeiro!",
            "Пока нет результатов. Сыграйте в бесконечном режиме и станьте первым!");
        public static string LeaderboardDelete => L(
            "Delete my online score", "Meine Online-Punkte löschen", "Supprimer mon score en ligne", "Borrar mis puntos en línea",
            "Elimina il mio punteggio online", "Apagar meus pontos online", "Удалить мой результат из сети");
        public static string LeaderboardDeleteConfirm => L(
            "Tap again to delete", "Zum Löschen erneut tippen", "Touche encore pour supprimer", "Toca otra vez para borrar",
            "Tocca di nuovo per eliminare", "Toque de novo para apagar", "Нажмите ещё раз для удаления");
        public static string LeaderboardYou(string name) => L(
            $"{name} (you)", $"{name} (du)", $"{name} (toi)", $"{name} (tú)", $"{name} (tu)", $"{name} (você)", $"{name} (вы)");

        public static string ScoreLabel => L("Score", "Punkte", "Score", "Puntos", "Punti", "Pontos", "Очки");
        public static string BestLabel => L("Best", "Rekord", "Record", "Récord", "Record", "Recorde", "Рекорд");
        public static string OrdersLabel => L("Orders", "Aufträge", "Commandes", "Pedidos", "Ordini", "Pedidos", "Заказов");
        public static string GameOverTitle => L("OOPS! TRY AGAIN?", "HOPPLA! NOCHMAL?", "OUPS ! ON RÉESSAIE ?", "¡UPS! ¿OTRA VEZ?", "OPS! RIPROVIAMO?", "OPA! TENTAR DE NOVO?", "УПС! ПОПРОБУЕМ ЕЩЁ?");
        public static string NextLevel => L("NEXT LEVEL", "NÄCHSTES LEVEL", "NIVEAU SUIVANT", "SIGUIENTE", "PROSSIMO", "PRÓXIMO", "ДАЛЬШЕ");
        public static string PlayAgain => L("PLAY AGAIN", "NOCHMAL", "REJOUER", "OTRA VEZ", "ANCORA", "JOGAR DE NOVO", "ЕЩЁ РАЗ");
        public static string OnboardingHint => L(
            "Drag & release • Merge matching kittens!", "Ziehen & loslassen • Gleiche Kätzchen verbinden!", "Glisse et relâche • Fusionne les chatons identiques !", "Arrastra y suelta • ¡Une gatitos iguales!", "Trascina e rilascia • Unisci gattini uguali!", "Arraste e solte • Junte gatinhos iguais!", "Води и отпускай • Соединяй одинаковых котят!");

        public static string ChooseLevel => L("CHOOSE LEVEL", "LEVEL WÄHLEN", "CHOISIR UN NIVEAU", "ELIGE NIVEL", "SCEGLI LIVELLO", "ESCOLHA O NÍVEL", "ВЫБЕРИ УРОВЕНЬ");
        public static string EndlessMode => L(
            "∞ ENDLESS MODE", "∞ ENDLOSMODUS", "∞ MODE INFINI", "∞ MODO INFINITO", "∞ MODALITÀ INFINITA", "∞ MODO INFINITO", "∞ БЕСКОНЕЧНЫЙ РЕЖИМ");
        public static string PrivacyPolicy => L("PRIVACY POLICY", "DATENSCHUTZRICHTLINIE", "POLITIQUE DE CONFIDENTIALITÉ", "POLÍTICA DE PRIVACIDAD", "INFORMATIVA SULLA PRIVACY", "POLÍTICA DE PRIVACIDADE", "ПОЛИТИКА КОНФИДЕНЦИАЛЬНОСТИ");
        public static string ResetProgress => L("RESET PROGRESS", "FORTSCHRITT ZURÜCKSETZEN", "RÉINITIALISER", "REINICIAR PROGRESO", "AZZERA PROGRESSI", "REDEFINIR PROGRESSO", "СБРОСИТЬ ПРОГРЕСС");
        public static string ResetAllTitle => L("Reset all progress?", "Alles zurücksetzen?", "Tout réinitialiser ?", "¿Reiniciar todo?", "Azzerare tutto?", "Redefinir tudo?", "Сбросить всё?");
        public static string ResetAllDesc => L(
            "Scores, levels and companions will reset.", "Punkte, Level und Gefährten werden zurückgesetzt.", "Les scores, niveaux et compagnons seront réinitialisés.", "Se reiniciarán las puntuaciones, niveles y compañeros.", "Punteggi, livelli e compagni verranno azzerati.", "Pontuações, níveis e companheiros serão redefinidos.", "Рекорды, уровни и спутники будут сброшены.");
        public static string Cancel => L("CANCEL", "ABBRECHEN", "ANNULER", "CANCELAR", "ANNULLA", "CANCELAR", "ОТМЕНА");
        public static string ResetConfirm => L("RESET", "ZURÜCKSETZEN", "RÉINITIALISER", "REINICIAR", "AZZERA", "REDEFINIR", "СБРОСИТЬ");
        public static string Close => L("CLOSE", "SCHLIESSEN", "FERMER", "CERRAR", "CHIUDI", "FECHAR", "ЗАКРЫТЬ");

        public static string CatStage(int stage, int total) => L(
            $"Stage {stage} of {total}", $"Stufe {stage} von {total}", $"Étape {stage} sur {total}",
            $"Etapa {stage} de {total}", $"Fase {stage} di {total}", $"Etapa {stage} de {total}",
            $"Ступень {stage} из {total}");
        public static string OrderLabel => L("Order", "Auftrag", "Commande", "Pedido", "Ordine", "Pedido", "Заказ");





        public static string ScoreLine(int score) => L(
            $"Score: {score}", $"Punkte: {score}", $"Score : {score}", $"Puntos: {score}", $"Punti: {score}", $"Pontos: {score}", $"Очки: {score}");

        public static string BestLine(int best) => L(
            $"Best: {best}",
            $"Rekord: {best}",
            $"Record : {best}",
            $"Récord: {best}",
            $"Record: {best}",
            $"Recorde: {best}",
            $"Рекорд: {best}");

        public static string BestAndOrders(int best, int orders) => L(
            $"Best: {best} • Orders: {orders}",
            $"Rekord: {best} • Aufträge: {orders}",
            $"Record : {best} • Commandes : {orders}",
            $"Récord: {best} • Pedidos: {orders}",
            $"Record: {best} • Ordini: {orders}",
            $"Recorde: {best} • Pedidos: {orders}",
            $"Рекорд: {best} • Заказов: {orders}");

        public static string CatBadge(string catName, int level) => L(
            $"{catName}  •  Lv. {level}",
            $"{catName}  •  Stufe {level}",
            $"{catName}  •  Niv. {level}",
            $"{catName}  •  Niv. {level}",
            $"{catName}  •  Liv. {level}",
            $"{catName}  •  Nív. {level}",
            $"{catName}  •  Уровень {level}");

        public static string SoundSetting(bool on) => L(
            $"SFX: {(on ? "ON" : "OFF")}",
            $"Soundeffekte: {(on ? "AN" : "AUS")}",
            $"Effets sonores : {(on ? "OUI" : "NON")}",
            $"Efectos: {(on ? "SÍ" : "NO")}",
            $"Effetti: {(on ? "SÌ" : "NO")}",
            $"Efeitos: {(on ? "SIM" : "NÃO")}",
            $"Звуки (SFX): {(on ? "ВКЛ" : "ВЫКЛ")}");

        public static string MusicSetting(bool on) => L(
            $"Music: {(on ? "ON" : "OFF")}",
            $"Musik: {(on ? "AN" : "AUS")}",
            $"Musique : {(on ? "OUI" : "NON")}",
            $"Música: {(on ? "SÍ" : "NO")}",
            $"Musica: {(on ? "SÌ" : "NO")}",
            $"Música: {(on ? "SIM" : "NÃO")}",
            $"Музыка: {(on ? "ВКЛ" : "ВЫКЛ")}");

        public static string HapticsSetting(bool on) => L(
            $"Haptics: {(on ? "ON" : "OFF")}",
            $"Vibration: {(on ? "AN" : "AUS")}",
            $"Vibration : {(on ? "OUI" : "NON")}",
            $"Vibración: {(on ? "SÍ" : "NO")}",
            $"Vibrazione: {(on ? "SÌ" : "NO")}",
            $"Vibração: {(on ? "SIM" : "NÃO")}",
            $"Вибрация: {(on ? "ВКЛ" : "ВЫКЛ")}");

        public static string GameOverSummary(int score, int best, string bestCat) => L(
            $"Score: {score}  (best: {best})\nBiggest kitten: {bestCat}",
            $"Punkte: {score}  (Rekord: {best})\nGrößtes Kätzchen: {bestCat}",
            $"Score : {score}  (record : {best})\nPlus grand chaton : {bestCat}",
            $"Puntos: {score}  (récord: {best})\nGatito más grande: {bestCat}",
            $"Punti: {score}  (record: {best})\nGattino più grande: {bestCat}",
            $"Pontos: {score}  (recorde: {best})\nMaior gatinho: {bestCat}",
            $"Очки: {score}  (рекорд: {best})\nКрупнейший котёнок: {bestCat}");

        public static string SupernovaToast(int bonusScore) => L(
            $"Supernova! +{bonusScore} pts",
            $"Supernova! +{bonusScore} Pkt.",
            $"Supernova ! +{bonusScore} pts",
            $"¡Supernova! +{bonusScore} pts",
            $"Supernova! +{bonusScore} punti",
            $"Supernova! +{bonusScore} pts",
            $"Сверхновая! +{bonusScore} очков");


        public static string OrderMergeCat(int number, string catName) => L(
            $"Order #{number}: Merge {catName}",
            $"Auftrag #{number}: Verschmelze {catName}",
            $"Commande #{number} : Fusionne {catName}",
            $"Pedido #{number}: Fusiona {catName}",
            $"Ordine #{number}: Unisci {catName}",
            $"Pedido #{number}: Junte {catName}",
            $"Заказ #{number}: Собери «{catName}»");

        public static string OrderGainScore(int number, int points) => L(
            $"Order #{number}: +{points} points",
            $"Auftrag #{number}: +{points} Punkte",
            $"Commande #{number} : +{points} points",
            $"Pedido #{number}: +{points} puntos",
            $"Ordine #{number}: +{points} punti",
            $"Pedido #{number}: +{points} pontos",
            $"Заказ #{number}: +{points} очков");

        public static string OrderCompleteStreak(int number, int streak) => L(
            $"Order #{number} (streak x{streak})!",
            $"Auftrag #{number} (Serie x{streak})!",
            $"Commande #{number} (série x{streak}) !",
            $"¡Pedido #{number} (racha x{streak})!",
            $"Ordine #{number} (serie x{streak})!",
            $"Pedido #{number} (sequência x{streak})!",
            $"Заказ #{number} (серия x{streak})!");

        public static string OrderComplete(int number) => L(
            $"Order #{number} complete!",
            $"Auftrag #{number} erfüllt!",
            $"Commande #{number} terminée !",
            $"¡Pedido #{number} completado!",
            $"Ordine #{number} completato!",
            $"Pedido #{number} concluído!",
            $"Заказ #{number} выполнен!");

        public static string OrderSkipped => L(
            "Order skipped!", "Auftrag übersprungen!", "Commande passée !", "¡Pedido saltado!", "Ordine saltato!", "Pedido pulado!", "Заказ заменён!");


        public static string FinalSettle(float remaining) => L(
            $"Final settle: {remaining:F1}s", $"Ende in: {remaining:F1}s", $"Fin dans : {remaining:F1}s",
            $"Final en: {remaining:F1}s", $"Finale tra: {remaining:F1}s", $"Final em: {remaining:F1}s", $"Финал через: {remaining:F1}с");

        // --- Catalog Content ---

        public static string Rarity(CatRarity rarity) => rarity switch
        {
            CatRarity.Common => L("Common", "Gewöhnlich", "Commun", "Común", "Comune", "Comum", "Обычный"),
            CatRarity.Rare => L("Rare", "Selten", "Rare", "Raro", "Raro", "Raro", "Редкий"),
            CatRarity.Epic => L("Epic", "Episch", "Épique", "Épico", "Epico", "Épico", "Эпический"),
            CatRarity.Legendary => L("Legendary", "Legendär", "Légendaire", "Legendario", "Leggendario", "Lendário", "Легендарный"),
            _ => ""
        };

        public static string CatName(string id) => id switch
        {
            "ginger" => L("Ginger", "Ginger", "Gingembre", "Jengibre", "Zenzero", "Gengibre", "Рыжик"),
            "calico" => L("Spotty", "Fleckchen", "Tacheté", "Manchitas", "Macchiolina", "Manchinha", "Пятнышко"),
            "siamese" => L("Tyson", "Tyson", "Tyson", "Tyson", "Tyson", "Tyson", "Тайсон"),
            "sphynx" => L("Pharaoh", "Pharao", "Pharaon", "Faraón", "Faraone", "Faraó", "Фараон"),
            "fold" => L("Cloudy", "Wölkchen", "Nuage", "Nubecita", "Nuvola", "Nuvem", "Тучка"),
            "persian" => L("Peach", "Pfirsich", "Pêche", "Melocotón", "Pesca", "Pêssego", "Персик"),
            "meowdonalds" => L("MeowDonald's", "MeowDonald's", "MeowDonald's", "MeowDonald's", "MeowDonald's", "MeowDonald's", "МяуДональдс"),
            "tier_0" => L("Beluga", "Beluga", "Beluga", "Beluga", "Beluga", "Beluga", "Белуга"),
            "tier_1" => L("Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Ви-Ви-Ви"),
            "tier_2" => L("Huh? Cat", "Huh?-Katze", "Chat Huh?", "Gato Huh?", "Gatto Huh?", "Gato Huh?", "Ась-Кот (Huh?)"),
            "tier_3" => L("OIIA Cat", "OIIA-Katze", "Chat OIIA", "Gato OIIA", "Gatto OIIA", "Gato OIIA", "УИИА-Кот"),
            "tier_4" => L("McCat", "McCat", "McChat", "McGato", "McGatto", "McGato", "МакКот"),
            "tier_5" => L("Happy Cat", "Happy-Katze", "Chat Happy", "Gato Happy", "Gatto Happy", "Gato Happy", "Хэппи-Кот"),
            "tier_6" => L("Scream Cat", "Schrei-Katze", "Chat Cri", "Gato Grito", "Gatto Urlo", "Gato Grito", "Орущий Кот"),
            "tier_7" => L("Sus Brow", "Sus-Blick", "Chat Sus", "Gato Sus", "Gatto Sus", "Gato Sus", "Кот-Скала"),
            "tier_8" => L("Sad Smudge", "Trauriger Smudge", "Smudge Triste", "Smudge Triste", "Smudge Triste", "Smudge Triste", "Грустный Смадж"),
            "tier_9" => L("Salad Smudge", "Salat-Smudge", "Smudge Salade", "Smudge Ensalada", "Smudge Insalata", "Smudge Salada", "Смадж с салатом"),
            "tier_10" => L("Gigachad Cat", "Gigachad-Kater", "Chat Gigachad", "Gato Gigachad", "Gatto Gigachad", "Gato Gigachad", "ГигаКот"),
            _ => id
        };

        public static string CatDescription(string id) => id switch
        {
            "tier_0" => L("Polite Discord legend — *ba-ding!*", "Höfliche Discord-Legende – *ba-ding!*", "Légende polie de Discord — *ba-ding !*", "Leyenda educada de Discord: ¡ba-ding!", "Leggenda educata di Discord: ba-ding!", "Lenda educada do Discord: ba-ding!", "Вежливая легенда Дискорда — «ба-зинг!»"),
            "ginger" => L("A sunny and playful ginger kitten.", "Ein verspieltes rotes Kätzchen.", "Un chaton roux et joueur.", "Un gatito naranja y juguetón.", "Un gattino rosso e giocherellone.", "Um gatinho ruivo e brincalhão.", "Солнечный и озорной рыжий котёнок."),
            "tier_1" => L("Tiny tongue out: wi-wi-wi!", "Zunge raus: wi-wi-wi!", "Petite langue tirée : wi-wi-wi !", "Lengüita afuera: ¡wi-wi-wi!", "Linguetta fuori: wi-wi-wi!", "Linguinha de fora: wi-wi-wi!", "Показывает язычок: «ви-ви-ви!»"),
            "calico" => L("A lucky little tricolor.", "Ein dreifarbiges Glückskätzchen.", "Un petit tricolore porte-bonheur.", "Un pequeño tricolor de la suerte.", "Un tricolore portafortuna.", "Um pequeno tricolor da sorte.", "Трёхцветка на удачу."),
            "tier_2" => L("Stares into your soul: HUH?!", "Starrt dich verständnislos an: HUH?!", "Te fixe sans comprendre : HUH ?!", "Te mira confundido: ¡¿HUH?!", "Ti fissa confuso: HUH?!", "Olha confuso: HUH?!", "Смотрит прямо в душу: «АСЬ?! (HUH?!)»"),
            "siamese" => L("A kitten with sapphire-blue eyes.", "Ein Kätzchen mit saphirblauen Augen.", "Un chaton aux yeux bleu saphir.", "Un gatito con ojos azul zafiro.", "Un gattino dagli occhi blu zaffiro.", "Um gatinho de olhos azul-safira.", "Котёнок с сапфировыми глазами."),
            "tier_3" => L("Spins at 9000 RPM: O-I-I-A-I-O!", "Dreht sich auf Hochtouren: O-I-I-A-I-O!", "Tourne à fond : O-I-I-A-I-O !", "Gira a toda velocidad: ¡O-I-I-A-I-O!", "Gira a mille: O-I-I-A-I-O!", "Gira sem parar: O-I-I-A-I-O!", "Крутится на сверхзвуке: «У-И-И-А-И-О!»"),
            "sphynx" => L("Big ears and a warm heart.", "Große Ohren und ein warmes Herz.", "De grandes oreilles et un cœur tendre.", "Orejas grandes y corazón tierno.", "Grandi orecchie e un cuore tenero.", "Orelhas grandes e um coração gentil.", "Большие ушки и доброе сердце."),
            "tier_4" => L("Night shift at the fryer: beep-beep-beep!", "Nachtschicht an der Fritteuse: Piep-Piep!", "Service de nuit aux frites : bip-bip !", "Turno nocturno en la freidora: ¡bip-bip!", "Turno di notte alla friggitrice: bip-bip!", "Turno da noite na fritadeira: bip-bip!", "Ночная смена на кассе: «пик-пик-пик!»"),
            "fold" => L("Folded ears and a soft plush coat.", "Knickohren und weiches Plüschfell.", "Des oreilles pliées et un pelage tout doux.", "Orejas plegadas y pelaje de peluche.", "Orecchie piegate e pelo morbidissimo.", "Orelhas dobradas e pelagem macia.", "Вислые ушки и плюшевая шёрстка."),
            "tier_5" => L("Dapper scarf gentleman: Happy, Happy, Happy!", "Schicker Schal-Gentleman: Happy, Happy, Happy!", "Gentleman en écharpe : Happy, Happy, Happy !", "Caballero con bufanda: ¡Happy, Happy, Happy!", "Gentiluomo con sciarpa: Happy, Happy, Happy!", "Cavalheiro de cachecol: Happy, Happy, Happy!", "Джентльмен в шарфике: «Хэппи, Хэппи, Хэппи!»"),
            "tier_6" => L("144p pure chaos scream: AAAA!", "144p pures Geschrei: AAAA!", "Cri en 144p : AAAA !", "Grito en 144p: ¡AAAA!", "Urlo in 144p: AAAA!", "Grito em 144p: AAAA!", "Крик души в 144p: «АААА!»"),
            "persian" => L("A fluffy cloud with bright eyes.", "Eine flauschige Wolke mit leuchtenden Augen.", "Un nuage de poils aux yeux brillants.", "Una nube peluda de ojos brillantes.", "Una nuvola soffice dagli occhi luminosi.", "Uma nuvem de pelo com olhos brilhantes.", "Пушистое облачко с яркими глазами."),
            "tier_7" => L("Raises one eyebrow — *VINE BOOM!*", "Hebt eine Augenbraue – *VINE BOOM!*", "Lève un sourcil — *VINE BOOM !*", "Levanta una ceja: ¡VINE BOOM!", "Alza un sopracciglio: VINE BOOM!", "Levanta a sobrancelha: VINE BOOM!", "Поднимает одну бровь — *VINE BOOM!*"),
            "meowdonalds" => L("A tabby in a takeaway bag — I'm lovin' it!", "Ein getigerter Kater im Mitnahmebeutel – ich liebe es!", "Un chat tigré dans un sac à emporter — j'adore !", "Un gato atigrado en una bolsa para llevar: ¡me encanta!", "Un gatto tigrato in un sacchetto da asporto: lo adoro!", "Um gato tigrado num saco de viagem — eu amo isso!", "Полосатый кот в пакете с едой — я это обожаю!"),
            "tier_8" => L("Sings in autotune: Meow, meow, meow, meow...", "Singt traurig: Meow, meow, meow, meow...", "Chante tristement : Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Грустно поёт: «Мяу, мяу, мяу, мяу...»"),
            "tier_9" => L("Monday left me broken — zero respect for salad.", "Monday left me broken – null Respekt vor Salat.", "Monday left me broken — zéro respect pour la salade.", "Monday left me broken: odia la ensalada.", "Monday left me broken: odia l'insalata.", "Monday left me broken: odeia salada.", "«Monday left me broken» — максимально осуждает салат."),
            "tier_10" => L("Ultimate jawline! Two Gigachad Cats trigger a Supernova!", "Ultimativer Kiefer! Zwei Gigachads lösen eine Supernova aus!", "Mâchoire ultime ! Deux Gigachads créent une supernova !", "¡Mandíbula legendaria! ¡Dos Gigachads crean una supernova!", "Mascella suprema! Due Gigachad creano una supernova!", "Queixo supremo! Dois Gigachads geram uma supernova!", "Абсолютная челюсть! Два ГигаКота вызывают Сверхновую!"),
            _ => ""
        };

        // --- Paid boosts ---

        public static string BoostShop => L("BOOSTS", "BOOSTS", "BOOSTS", "BOOSTS", "BOOST", "BOOSTS", "БУСТЫ");
        public static string SecondChance => L("SECOND CHANCE", "ZWEITE CHANCE", "SECONDE CHANCE", "SEGUNDA OPORTUNIDAD", "SECONDA CHANCE", "SEGUNDA CHANCE", "ВТОРОЙ ШАНС");
        public static string SecondChanceHint => L(
            "Remove the top kittens and keep playing? Once per game.", "Die obersten Kätzchen entfernen und weiterspielen? Einmal pro Spiel.",
            "Retirer les chatons du haut et continuer ? Une fois par partie.", "¿Quitar los gatitos de arriba y seguir jugando? Una vez por partida.",
            "Rimuovere i gattini in alto e continuare? Una volta a partita.", "Remover os gatinhos de cima e continuar? Uma vez por partida.",
            "Убрать верхних котят и играть дальше? Один раз за игру.");
        public static string UseSecondChance(int left) => L(
            $"CONTINUE ×{left}", $"WEITER ×{left}", $"CONTINUER ×{left}", $"CONTINUAR ×{left}", $"CONTINUA ×{left}", $"CONTINUAR ×{left}", $"ПРОДОЛЖИТЬ ×{left}");
        public static string EndGame => L("END GAME", "SPIEL BEENDEN", "TERMINER", "TERMINAR", "TERMINA", "TERMINAR", "ЗАВЕРШИТЬ");
        public static string BoostsOwned(int removes, int shakes, int chances) =>
            $"{RemoveSkill} ×{removes}   {ShakeSkill} ×{shakes}   {SecondChance} ×{chances}";

        public static string PackName(BoostPack pack) => pack.ProductId switch
        {
            BoostCatalog.RemovePackId => $"{RemoveSkill} ×{pack.Removes}",
            BoostCatalog.ShakePackId => $"{ShakeSkill} ×{pack.Shakes}",
            BoostCatalog.SecondChancePackId => $"{SecondChance} ×{pack.SecondChances}",
            BoostCatalog.BundleId => L("BOOST BUNDLE", "BOOST-PAKET", "PACK DE BOOSTS", "PACK DE BOOSTS", "PACCHETTO BOOST", "PACOTE DE BOOSTS", "НАБОР БУСТОВ"),
            _ => ""
        };

        public static string PackDescription(BoostPack pack) => pack.ProductId switch
        {
            BoostCatalog.RemovePackId => L("Take any kitten out of the jar", "Nimm ein beliebiges Kätzchen aus dem Glas", "Retire un chaton du bocal", "Saca cualquier gatito del tarro", "Togli un gattino dal barattolo", "Tire qualquer gatinho do pote", "Убирает любого котёнка из банки"),
            BoostCatalog.ShakePackId => L("Shake the jar to mix the kittens", "Schüttle das Glas und mische die Kätzchen", "Secoue le bocal pour mélanger les chatons", "Agita el tarro y mezcla los gatitos", "Scuoti il barattolo e mescola i gattini", "Agite o pote e misture os gatinhos", "Встряхивает банку и перемешивает котят"),
            BoostCatalog.SecondChancePackId => L("Keep playing when the jar overflows", "Spiel weiter, wenn das Glas überläuft", "Continue quand le bocal déborde", "Sigue jugando cuando el tarro se desborda", "Continua quando il barattolo trabocca", "Continue quando o pote transbordar", "Игра продолжится, если банка переполнится"),
            BoostCatalog.BundleId => $"{RemoveSkill} ×{pack.Removes}, {ShakeSkill} ×{pack.Shakes}, {SecondChance} ×{pack.SecondChances}",
            _ => ""
        };

        public static string StoreStatus(BoostStoreStatus status) => status switch
        {
            BoostStoreStatus.Connecting => L("Connecting to the store…", "Verbindung zum Store…", "Connexion à la boutique…", "Conectando con la tienda…", "Connessione allo store…", "Conectando à loja…", "Подключаемся к магазину…"),
            BoostStoreStatus.Unavailable => L("The store is unavailable. Check your connection and open this window again.", "Der Store ist nicht erreichbar. Prüfe deine Verbindung und öffne das Fenster erneut.", "Boutique indisponible. Vérifie ta connexion et rouvre cette fenêtre.", "La tienda no está disponible. Revisa tu conexión y vuelve a abrir esta ventana.", "Lo store non è disponibile. Controlla la connessione e riapri questa finestra.", "A loja está indisponível. Verifique a conexão e abra esta janela novamente.", "Магазин недоступен. Проверь интернет и открой это окно снова."),
            BoostStoreStatus.Buying => L("Finishing your purchase…", "Kauf wird abgeschlossen…", "Achat en cours…", "Completando la compra…", "Acquisto in corso…", "Concluindo a compra…", "Завершаем покупку…"),
            BoostStoreStatus.WaitingForApproval => L("Waiting for payment approval. Boosts arrive once it is approved.", "Warten auf Zahlungsfreigabe. Die Boosts kommen nach der Freigabe.", "En attente d'approbation du paiement. Les boosts arriveront ensuite.", "Esperando la aprobación del pago. Los boosts llegarán después.", "In attesa di approvazione del pagamento. I boost arriveranno dopo.", "Aguardando aprovação do pagamento. Os boosts chegam depois.", "Ждём подтверждения оплаты. Бусты появятся после него."),
            BoostStoreStatus.PurchaseFailed => L("The purchase did not go through.", "Der Kauf wurde nicht abgeschlossen.", "L'achat n'a pas abouti.", "La compra no se completó.", "L'acquisto non è andato a buon fine.", "A compra não foi concluída.", "Покупка не прошла."),
            BoostStoreStatus.Purchased => L("Thank you! Your boosts are ready.", "Danke! Deine Boosts sind bereit.", "Merci ! Tes boosts sont prêts.", "¡Gracias! Tus boosts están listos.", "Grazie! I tuoi boost sono pronti.", "Obrigado! Seus boosts estão prontos.", "Спасибо! Бусты уже у тебя."),
            _ => ""
        };

        // --- Tutorial levels, stars & skills ---

        public static string Tutorial => L("TUTORIAL", "LERNEN", "TUTORIEL", "TUTORIAL", "TUTORIAL", "TUTORIAL", "ОБУЧЕНИЕ");
        public static string LevelSelectTitle => L("CHOOSE LEVEL", "LEVEL WÄHLEN", "CHOISIR UN NIVEAU", "ELIGE NIVEL", "SCEGLI LIVELLO", "ESCOLHA O NÍVEL", "ВЫБЕРИ УРОВЕНЬ");
        public static string LevelNumber(int number) => L(
            $"Level {number}", $"Level {number}", $"Niveau {number}", $"Nivel {number}",
            $"Livello {number}", $"Nível {number}", $"Уровень {number}");
        public static string Locked => L("LOCKED", "GESPERRT", "VERROUILLÉ", "BLOQUEADO", "BLOCCATO", "BLOQUEADO", "ЗАКРЫТО");
        public static string GoalMergeTier(string cat) => L(
            $"Goal: merge up to {cat}", $"Ziel: bis {cat} verschmelzen", $"Objectif : fusionner jusqu'à {cat}",
            $"Meta: fusionar hasta {cat}", $"Obiettivo: unisci fino a {cat}", $"Meta: juntar até {cat}", $"Цель: слить до «{cat}»");
        public static string GoalScore(int score) => L(
            $"Goal: {score} points", $"Ziel: {score} Punkte", $"Objectif : {score} points",
            $"Meta: {score} puntos", $"Obiettivo: {score} punti", $"Meta: {score} pontos", $"Цель: {score} очков");
        public static string DropsLeft(int left) => L(
            $"Drops left: {left}", $"Würfe übrig: {left}", $"Lancers restants : {left}",
            $"Tiros restantes: {left}", $"Lanci rimasti: {left}", $"Arremessos restantes: {left}", $"Осталось бросков: {left}");
        public static string LevelCompleteTitle => L(
            "LEVEL COMPLETE!", "LEVEL GESCHAFFT!", "NIVEAU TERMINÉ !", "¡NIVEL COMPLETADO!", "LIVELLO COMPLETATO!", "NÍVEL CONCLUÍDO!", "УРОВЕНЬ ПРОЙДЕН!");
        public static string LevelFailTitle => L(
            "OOPS! LEVEL FAILED", "HOPPLA! LEVEL VERFEHLT", "OUPS ! NIVEAU ÉCHOUÉ", "¡UPS! NIVEL FALLIDO", "OPS! LIVELLO FALLITO", "OPA! NÍVEL FALHOU", "УПС! УРОВЕНЬ ПРОВАЛЕН");
        public static string Retry => L("RETRY", "NOCHMAL", "RÉESSAYER", "REINTENTAR", "RIPROVA", "TENTAR DE NOVO", "ПОВТОРИТЬ");
        public static string BackToLevels => L("LEVELS", "LEVEL", "NIVEAUX", "NIVELES", "LIVELLI", "NÍVEIS", "К УРОВНЯМ");
        public static string PawCoinsLabel(int coins) => L(
            $"Paw coins: {coins}", $"Pfotenmünzen: {coins}", $"Pièces patte : {coins}",
            $"Monedas de pata: {coins}", $"Monete zampa: {coins}", $"Moedas de pata: {coins}", $"Лапки: {coins}");
        public static string CoinsEarned(int coins) => L(
            $"+{coins} paw coins!", $"+{coins} Pfotenmünzen!", $"+{coins} pièces patte !",
            $"¡+{coins} monedas de pata!", $"+{coins} monete zampa!", $"+{coins} moedas de pata!", $"+{coins} лапок!");
        public static string BuyRemove(int cost) => L(
            $"Remove +1 — {cost} paws", $"Entfernen +1 — {cost} Pfoten", $"Retrait +1 — {cost} pattes",
            $"Quitar +1 — {cost} patas", $"Rimuovi +1 — {cost} zampe", $"Remover +1 — {cost} patas", $"Убрать +1 — {cost} лапки");
        public static string RemoveSkill => L("REMOVE", "ENTFERNEN", "RETIRER", "QUITAR", "RIMUOVI", "REMOVER", "УБРАТЬ");
        public static string ShakeSkill => L("SHAKE", "SCHÜTTELN", "SECOUER", "AGITAR", "SCUOTI", "AGITAR", "ВЗБУЧКА");
        public static string RemoveHint => L(
            "Tap a kitten to remove it", "Tippe ein Kätzchen an", "Touche un chaton pour le retirer", "Toca un gatito para quitarlo", "Tocca un gattino per rimuoverlo", "Toque num gatinho para removê-lo", "Нажми на котёнка, чтобы убрать");
        public static string ChargeLabel(string name, int count) => L(
            $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}");
        public static string HeavyDiedToast => L(
            "Heavy minis bumped heads! +60", "Schwere Minis kollidiert! +60", "Mini-lourds se sont cognés ! +60",
            "¡Mini pesados chocaron! +60", "Mini-pesanti si sono scontrati! +60", "Minis pesados bateram! +60", "Тяжёлые малыши столкнулись! +60");

        public static string LevelTitle(string id) => id switch
        {
            "l01" => L("First Kittens", "Erste Kätzchen", "Premiers chatons", "Primeros gatitos", "Primi gattini", "Primeiros gatinhos", "Первые котята"),
            "l02" => L("Five Tails", "Fünf Schwänze", "Cinq queues", "Cinco colas", "Cinque code", "Cinco rabos", "Пять хвостов"),
            "l03" => L("Eleven Kittens", "Elf Kätzchen", "Onze chatons", "Once gatitos", "Undici gattini", "Onze gatinhos", "Одиннадцать котят"),
            "l04" => L("Heavy Mini", "Schwerer Mini", "Mini lourd", "Mini pesado", "Mini pesante", "Mini pesado", "Тяжёлый малыш"),
            "l05" => L("One Too Many", "Einer zu viel", "Un de trop", "Uno de más", "Uno di troppo", "Um a mais", "Лишний котёнок"),
            "l06" => L("Shake It Up", "Gut durchschütteln", "Secoue tout", "Agita bien", "Scuoti bene", "Agite bem", "Взбучка"),
            "l07" => L("Narrow Neck", "Enger Hals", "Col étroit", "Cuello estrecho", "Collo stretto", "Gargalo estreito", "Узкое горлышко"),
            "l08" => L("Tilted Jar", "Schiefes Glas", "Bocal incliné", "Frasco inclinado", "Barattolo inclinato", "Pote inclinado", "Наклонная колба"),
            "l09" => L("The Divider", "Die Trennwand", "La cloison", "El tabique", "Il divisorio", "A divisória", "Перегородка"),
            "l10" => L("Heavy Mix", "Schwere Mischung", "Mélange lourd", "Mezcla pesada", "Misto pesante", "Mistura pesada", "Разный вес"),
            "l11" => L("Swinging Jar", "Schaukelglas", "Bocal à bascule", "Frasco columpio", "Barattolo a dondolo", "Pote balanço", "Качели"),
            "l12" => L("Final Exam", "Prüfung", "Examen final", "Examen final", "Esame finale", "Exame final", "Экзамен"),
            _ => id
        };

        public static string LevelHint(string id) => id switch
        {
            "l01" => L(
                "Drag & release to drop. Match two identical kittens to merge them!",
                "Ziehen & loslassen. Zwei gleiche Kätzchen verschmelzen!",
                "Glisse & relâche. Fusionne deux chatons identiques !",
                "Arrastra y suelta. ¡Une dos gatitos iguales!",
                "Trascina e rilascia. Unisci due gattini uguali!",
                "Arraste e solte. Junte dois gatinhos iguais!",
                "Води и отпускай. Соединяй двух одинаковых котят!"),
            "l02" => L(
                "New kittens! Merge up to the Siamese.",
                "Neue Kätzchen! Verschmelze bis zur Siamkatze.",
                "Nouveaux chatons ! Fusionne jusqu’au siamois.",
                "¡Nuevos gatitos! Fusiona hasta el siamés.",
                "Nuovi gattini! Unisci fino al siamese.",
                "Novos gatinhos! Junte até o siamês.",
                "Новые котята! Собери до сиамца."),
            "l03" => L(
                "The whole 11-kitten chain is open now!",
                "Die ganze 11er-Kette ist jetzt offen!",
                "Toute la chaîne de 11 chatons est ouverte !",
                "¡Toda la cadena de 11 gatitos está abierta!",
                "Tutta la catena di 11 gattini è aperta!",
                "Toda a corrente de 11 gatinhos está aberta!",
                "Вся цепочка из 11 котят теперь открыта!"),
            "l04" => L(
                "Heavy minis fall like stones and shove kittens. Two of them vanish on merge!",
                "Schwere Minis fallen wie Steine und drängen Kätzchen. Zwei verschwinden beim Verschmelzen!",
                "Les minis lourds tombent comme des pierres et bousculent les chatons. Deux disparaissent en fusionnant !",
                "Los minis pesados caen como piedras y empujan. ¡Dos desaparecen al fusionarse!",
                "I mini pesanti cadono come pietre e spingono i gattini. Due spariscono se uniti!",
                "Minis pesados caem como pedras e empurram. Dois somem ao juntar!",
                "Тяжёлые малыши падают камнем и расталкивают котят. Два таких исчезают при слиянии!"),
            "l05" => L(
                "Tap REMOVE, then pick any kitten to delete it. Charges are earned or bought with paw coins.",
                "Tippe ENTFERNEN und wähle ein Kätzchen. Ladungen verdienst oder kaufst du mit Pfotenmünzen.",
                "Touche RETIRER puis un chaton pour l'effacer. Les charges s'obtiennent ou s'achètent avec des pièces patte.",
                "Toca QUITAR y elige un gatito para borrarlo. Los cargos se ganan o compran con monedas de pata.",
                "Tocca RIMUOVI e scegli un gattino. Le cariche si guadagnano o comprano con monete zampa.",
                "Toque REMOVER e escolha um gatinho. Cargas são ganhas ou compradas com moedas de pata.",
                "Нажми «Убрать» и выбери любого котёнка. Заряды зарабатываются или покупаются за лапки."),
            "l06" => L(
                "Tap SHAKE to jostle the jar and break up a jam!",
                "Tippe SCHÜTTELN, um das Glas zu rütteln und den Stau zu lösen!",
                "Touche SECOUER pour secouer le bocal et débloquer la pile !",
                "¡Toca AGITAR para sacudir el frasco y desatascar la pila!",
                "Tocca SCUOTI per scuotere il barattolo e sbloccare il mucchio!",
                "Toque AGITAR para sacudir o pote e desemperrar a pilha!",
                "Нажми «Взбучка», чтобы встряхнуть колбу и развалить затор!"),
            "l07" => L(
                "Narrow neck! Aim carefully through the opening.",
                "Enger Hals! Ziele vorsichtig durch die Öffnung.",
                "Col étroit ! Vise bien à travers l'ouverture.",
                "¡Cuello estrecho! Apunta con cuidado por la abertura.",
                "Collo stretto! Mira bene attraverso l'apertura.",
                "Gargalo estreito! Mire com cuidado pela abertura.",
                "Узкое горлышко! Целься точнее в отверстие."),
            "l08" => L(
                "The jar is tilted: kittens roll to the low side.",
                "Das Glas ist schief: Kätzchen rollen zur tiefen Seite.",
                "Le bocal est incliné : les chatons roulent vers le bas.",
                "El frasco está inclinado: los gatitos ruedan al lado bajo.",
                "Il barattolo è inclinato: i gattini rotolano verso il basso.",
                "O pote está inclinado: os gatinhos rolam para o lado baixo.",
                "Колба наклонена: котята скатываются вбок."),
            "l09" => L(
                "A divider splits the jar in two — build a bridge over it!",
                "Eine Trennwand teilt das Glas — baut eine Brücke darüber!",
                "Une cloison coupe le bocal — construis un pont par-dessus !",
                "Un tabique divide el frasco: ¡construye un puente encima!",
                "Un divisorio divide il barattolo: costruisci un ponte sopra!",
                "Uma divisória divide o pote: construa uma ponte por cima!",
                "Перегородка делит колбу на две секции — стройте мостик сверху!"),
            "l10" => L(
                "Kittens have different weights now. Watch out for heavy minis!",
                "Kätzchen haben jetzt verschiedene Gewichte. Achtung vor schweren Minis!",
                "Les chatons ont des poids différents. Attention aux minis lourds !",
                "Los gatitos tienen pesos distintos. ¡Cuidado con los minis pesados!",
                "I gattini hanno pesi diversi. Attenti ai mini pesanti!",
                "Os gatinhos têm pesos diferentes. Cuidado com os minis pesados!",
                "Котята весят по-разному. Осторожнее с тяжёлыми малышами!"),
            "l11" => L(
                "The jar slowly swings side to side — time your drops!",
                "Das Glas schwingt langsam hin und her — wirf im richtigen Moment!",
                "Le bocal se balance doucement — choisis le bon moment !",
                "El frasco se balance despacio: ¡elige el momento!",
                "Il barattolo oscilla piano: scegli il momento giusto!",
                "O pote balança devagar: escolha o momento certo!",
                "Колба плавно качается — ловите момент для броска!"),
            "l12" => L(
                "Final exam: heavy minis, remove, shake and all 11 kittens!",
                "Prüfung: schwere Minis, Entfernen, Schütteln und alle 11 Kätzchen!",
                "Examen final : minis lourds, retrait, secousse et les 11 chatons !",
                "Examen final: ¡minis pesados, quitar, agitar y los 11 gatitos!",
                "Esame finale: mini pesanti, rimozione, scossa e tutti gli 11 gattini!",
                "Exame final: minis pesados, remover, agitar e todos os 11 gatinhos!",
                "Экзамен: тяжёлые малыши, уборка, взбучка и все 11 котят!"),
            _ => ""
        };
    }
}
