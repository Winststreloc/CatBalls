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

        public static string Play => L("Play", "Spielen", "Jouer", "Jugar", "Gioca", "Jogar", "Играть");
        public static string MyCompanions => L("My kittens", "Meine Kätzchen", "Mes chatons", "Mis gatitos", "I miei gattini", "Meus gatinhos", "Мои котята");
        public static string UnlockCompanion(int cost) => L(
            $"Unlock · {cost} paws", $"Freischalten · {cost} Pfoten", $"Débloquer · {cost} pattes",
            $"Desbloquear · {cost} patas", $"Sblocca · {cost} zampe", $"Desbloquear · {cost} patas", $"Открыть · {cost} лап.");
        public static string UpgradeCompanion(int cost) => L(
            $"Upgrade · {cost} paws", $"Verbessern · {cost} Pfoten", $"Améliorer · {cost} pattes",
            $"Mejorar · {cost} patas", $"Potenzia · {cost} zampe", $"Melhorar · {cost} patas", $"Улучшить · {cost} лап.");
        public static string CompanionStats(int level, int bonus) => L(
            $"Level {level} · +{bonus}% merge points in Endless",
            $"Stufe {level} · +{bonus}% Fusionspunkte im Endlosmodus",
            $"Niv. {level} · +{bonus}% de points de fusion en mode infini",
            $"Nivel {level} · +{bonus}% de puntos de fusión en modo infinito",
            $"Liv. {level} · +{bonus}% punti fusione in modalità infinita",
            $"Nível {level} · +{bonus}% de pontos de fusão no modo infinito",
            $"Уровень {level} · +{bonus}% к очкам за слияния в бесконечном режиме");
        public static string Exit => L("Exit", "Beenden", "Quitter", "Salir", "Esci", "Sair", "Выйти");
        public static string Continue => L("Continue", "Weiter", "Continuer", "Continuar", "Continua", "Continuar", "Продолжить");
        public static string Next => L("Next", "Nächste", "Suivant", "Sigue", "Dopo", "Próximo", "Далее");
        public static string GameOver => L("Game over", "Spiel vorbei", "Partie terminée", "Fin del juego", "Fine partita", "Fim de jogo", "Игра окончена");
        public static string NewRecord => L("New record!", "Neuer Rekord!", "Nouveau record !", "¡Nuevo récord!", "Nuovo record!", "Novo recorde!", "Новый рекорд!");
        public static string Sound => L("Sound", "Sound", "Sons", "Sonido", "Suoni", "Som", "Звуки");
        public static string Music => L("Music", "Musik", "Musique", "Música", "Musica", "Música", "Музыка");
        public static string Vibration => L("Vibration", "Vibration", "Vibration", "Vibración", "Vibrazione", "Vibração", "Вибрация");
        public static string Offline => L("Offline", "Offline", "Hors ligne", "Sin conexión", "Offline", "Offline", "Нет сети");
        public static string CatLockedHint => L("Merge up to this cat to unlock it", "Verschmelze bis zu dieser Katze", "Fusionne jusqu'à ce chat pour le débloquer", "Fusiona hasta este gato para verlo", "Unisci fino a questo gatto", "Junte até este gato para liberar", "Сначала открой этого кота в игре");
        public static string Restart => L("Restart", "Neustart", "Recommencer", "Reiniciar", "Ricomincia", "Reiniciar", "Заново");
        public static string Settings => L("Settings", "Einstellungen", "Réglages", "Ajustes", "Impostazioni", "Ajustes", "Настройки");
        public static string MainMenu => L("Main menu", "Hauptmenü", "Menu principal", "Menú principal", "Menu principale", "Menu principal", "В меню");
        public static string Paw => L("PAW", "PFOTE", "PATTE", "PATA", "ZAMPA", "PATA", "ЛАПКА");
        public static string Upgrades => L("UPGRADES", "UPGRADES", "AMÉLIORATIONS", "MEJORAS", "POTENZIAMENTI", "MELHORIAS", "ПРОКАЧКА НАВЫКОВ");
        public static string Selected => L("Active", "Aktiv", "Actif", "Activo", "Attivo", "Ativo", "Выбран");
        public static string Select => L("Select", "Wählen", "Choisir", "Elegir", "Scegli", "Escolher", "Выбрать");
        public static string Max => L("Max level", "Max. Stufe", "Niveau max", "Nivel máximo", "Livello massimo", "Nível máximo", "Максимум");
        // --- Meme captions ---
        public static string MemeToBeContinued => L("To be continued", "Fortsetzung folgt", "À suivre", "Continuará", "Continua…", "Continua…", "Продолжение следует");
        public static string MemeBruh => L("Bruh.", "Bruh.", "Bruh.", "Bruh.", "Bruh.", "Bruh.", "Ну всё.");
        public static string MemeBoss => L("Like a boss", "Wie ein Boss", "Comme un boss", "Como un jefe", "Da vero boss", "Tipo chefe", "Как босс");
        public static string MemeWaitWhat => L("Wait, what?!", "Moment, was?!", "Attends, quoi ?!", "Espera, ¡¿qué?!", "Aspetta, cosa?!", "Pera, o quê?!", "Так, стоп!");
        public static string MemeHuh => L("Huh?", "Hä?", "Hein ?", "¿Eh?", "Eh?", "Hã?", "Ась?");
        public static string MemeTooEasy => L("Too easy", "Zu einfach", "Trop facile", "Muy fácil", "Troppo facile", "Fácil demais", "Изи");
        public static string MemeTreat => L("Treat yourself!", "Gönn dir!", "Fais-toi plaisir !", "¡Date un gusto!", "Fatti un regalo!", "Se dê um mimo!", "Побалуй себя!");
        public static string MemeNooo => L("Nooooo!", "Neeeein!", "Noooon !", "¡Nooooo!", "Nooooo!", "Nãããão!", "Неееет!");
        public static string MemePickMe => L("Pick me!", "Nimm mich!", "Choisis-moi !", "¡Elígeme!", "Scegli me!", "Me escolhe!", "Выбери меня!");
        /// <summary>What the cat on the main menu says; a new line on every visit.</summary>
        public static string[] MenuLines => new[]
        {
            L("Just one more game", "Nur noch eine Runde", "Allez, une dernière", "Solo una más", "Ancora una e basta", "Só mais uma", "Ещё разок и спать"),
            L("Human, play!", "Mensch, spiel!", "Humain, joue !", "¡Humano, juega!", "Umano, gioca!", "Humano, joga!", "Человек, играй!"),
            L("The boss isn't looking", "Der Chef guckt nicht", "Le chef ne regarde pas", "El jefe no mira", "Il capo non guarda", "O chefe não está vendo", "Начальник не видит"),
            L("Much score. Very wow.", "Viel Punkte. Sehr wow.", "Très score. Beaucoup wow.", "Muchos puntos. Muy wow.", "Molto punti. Tanto wow.", "Muito ponto. Tão uau.", "Много очков. Очень вау.")
        };

        // --- Leaderboard ---
        public static string Leaderboard => L("Leaderboard", "Bestenliste", "Classement", "Clasificación", "Classifica", "Classificação", "Таблица лидеров");
        public static string LeaderboardJoin => L("Join", "Mitmachen", "Participer", "Participar", "Partecipa", "Participar", "Участвовать");
        public static string LeaderboardJoinInfo => L(
            "Other players will see your best score and a cat nickname you can change. Unity stores them for us. You can delete your score in Settings. If you use Game Center or Google Play Games, your score also appears there under your name.",
            "Andere sehen deinen Rekord und einen Katzennamen, den du ändern kannst. Unity speichert beides für uns. Löschen kannst du es in den Einstellungen. Wenn du Game Center oder Google Play Spiele nutzt, erscheint er auch dort unter deinem Namen.",
            "Les autres joueurs verront ton record et un pseudo de chat modifiable. Unity les stocke pour nous. Tu peux supprimer ton score dans les réglages. Si tu utilises Game Center ou Google Play Jeux, il y apparaîtra aussi sous ton nom.",
            "Otros jugadores verán tu récord y un apodo gatuno que puedes cambiar. Unity los guarda por nosotros. Puedes borrar tus puntos en Ajustes. Si usas Game Center o Google Play Juegos, también aparecerán allí con tu nombre.",
            "Gli altri vedranno il tuo record e un nome da gatto che puoi cambiare. Unity li conserva per noi. Puoi eliminare il punteggio nelle impostazioni. Se usi Game Center o Google Play Giochi, apparirà anche lì con il tuo nome.",
            "Outros jogadores verão seu recorde e um apelido de gato que você pode mudar. A Unity os guarda para nós. Você pode apagar seus pontos nas configurações. Se você usa o Game Center ou o Google Play Games, eles também aparecem lá com seu nome.",
            "Ваш рекорд и кошачье имя увидят другие игроки. Имя можно сменить. Данные хранит для нас Unity. Удалить результат можно в настройках. Если вы пользуетесь Game Center или Google Play Играми, рекорд появится и там под вашим именем.");
        public static string LeaderboardAgree => L("OK", "OK", "OK", "OK", "OK", "OK", "ОК");
        public static string LeaderboardDecline => L("Don't take part", "Nicht mitmachen", "Ne pas participer", "No participar", "Non partecipare", "Não participar", "Не участвовать");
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
        public static string LeaderboardDeleteTitle => L("Delete score?", "Punkte löschen?", "Supprimer le score ?", "¿Borrar puntos?", "Eliminare i punti?", "Apagar pontos?", "Удалить результат?");
        public static string LeaderboardDeleteInfo => L(
            "Your score and nickname will disappear from the leaderboard. New scores won't be sent until you join again. Your progress in the game stays. Scores in Game Center and Google Play Games stay there.",
            "Deine Punkte und dein Name verschwinden aus der Bestenliste. Neue Punkte werden erst gesendet, wenn du wieder mitmachst. Dein Spielfortschritt bleibt. Punkte in Game Center und Google Play Spiele bleiben dort.",
            "Ton score et ton pseudo disparaîtront du classement. Aucun score ne sera envoyé tant que tu ne participes pas à nouveau. Ta progression reste. Les scores de Game Center et Google Play Jeux y restent.",
            "Tus puntos y tu apodo desaparecerán de la clasificación. No se enviarán más hasta que vuelvas a participar. Tu progreso en el juego se conserva. Los puntos de Game Center y Google Play Juegos siguen allí.",
            "Il tuo punteggio e il nome spariranno dalla classifica. Non ne invieremo altri finché non partecipi di nuovo. I progressi nel gioco restano. I punteggi in Game Center e Google Play Giochi restano lì.",
            "Seus pontos e seu apelido vão sumir da classificação. Nada mais será enviado até você participar de novo. Seu progresso no jogo continua. Os pontos no Game Center e no Google Play Games continuam lá.",
            "Ваши очки и имя исчезнут из таблицы лидеров. Новые очки не будут отправляться, пока вы снова не решите участвовать. Прогресс в игре останется. Очки в Game Center и Google Play Играх останутся там.");
        public static string Delete => L("Delete", "Löschen", "Supprimer", "Borrar", "Elimina", "Apagar", "Удалить");
        public static string Nickname => L("Nickname", "Spitzname", "Pseudo", "Apodo", "Nome", "Apelido", "Ваше имя");
        public static string NicknameChange => L("Change nickname", "Namen ändern", "Changer de pseudo", "Cambiar apodo", "Cambia nome", "Mudar apelido", "Сменить имя");
        public static string NicknameInfo => L(
            "Pick two words. Other players will see this name.", "Wähle zwei Wörter. Andere sehen diesen Namen.",
            "Choisis deux mots. Les autres joueurs verront ce nom.", "Elige dos palabras. Otros jugadores verán este nombre.",
            "Scegli due parole. Gli altri giocatori vedranno questo nome.", "Escolha duas palavras. Outros jogadores verão este nome.",
            "Выберите два слова. Это имя увидят другие игроки.");
        public static string NicknameRandom => L("Random", "Zufällig", "Au hasard", "Al azar", "A caso", "Aleatório", "Случайное");
        public static string Save => L("Save", "Speichern", "Enregistrer", "Guardar", "Salva", "Salvar", "Сохранить");
        public static string LeaderboardYou(string name) => L(
            $"{name} (you)", $"{name} (du)", $"{name} (toi)", $"{name} (tú)", $"{name} (tu)", $"{name} (você)", $"{name} (вы)");

        // --- Game Center and Google Play Games ---
        public static string GameCenterSignIn => L(
            "Sign in to Game Center in Settings!", "Melde dich in den Einstellungen bei Game Center an!", "Connecte-toi à Game Center dans Réglages !",
            "¡Entra en Game Center desde Ajustes!", "Accedi a Game Center in Impostazioni!", "Entre no Game Center em Ajustes!",
            "Войдите в Game Center в настройках!");

        public static string ScoreLabel => L("Score", "Punkte", "Score", "Puntos", "Punti", "Pontos", "Очки");
        public static string BestLabel => L("Best", "Rekord", "Record", "Récord", "Record", "Recorde", "Рекорд");
        public static string OrdersLabel => L("Orders", "Aufträge", "Commandes", "Pedidos", "Ordini", "Pedidos", "Заказов");
        public static string PlayAgain => L("Play again", "Nochmal spielen", "Rejouer", "Jugar otra vez", "Gioca ancora", "Jogar de novo", "Ещё раз");
        public static string OnboardingHint => L(
            "Drag & release • Merge matching kittens!", "Ziehen & loslassen • Gleiche Kätzchen verbinden!", "Glisse et relâche • Fusionne les chatons identiques !", "Arrastra y suelta • ¡Une gatitos iguales!", "Trascina e rilascia • Unisci gattini uguali!", "Arraste e solte • Junte gatinhos iguais!", "Води и отпускай • Соединяй одинаковых котят!");

        public static string PrivacyPolicy => L("Privacy policy", "Datenschutz", "Confidentialité", "Privacidad", "Privacy", "Privacidade", "Конфиденциальность");
        public static string ResetProgress => L("Reset progress", "Fortschritt zurücksetzen", "Réinitialiser la progression", "Reiniciar progreso", "Azzera progressi", "Redefinir progresso", "Сбросить прогресс");
        public static string ResetAllTitle => L("Reset all progress?", "Alles zurücksetzen?", "Tout réinitialiser ?", "¿Reiniciar todo?", "Azzerare tutto?", "Redefinir tudo?", "Сбросить всё?");
        public static string ResetAllDesc => L(
            "Your record, paws and companions will reset.", "Rekord, Pfoten und Gefährten werden zurückgesetzt.", "Le record, les pattes et les compagnons seront réinitialisés.", "Se reiniciarán el récord, las patas y los compañeros.", "Record, zampe e compagni verranno azzerati.", "O recorde, as patas e os companheiros serão redefinidos.", "Рекорд, лапки и спутники будут сброшены.");
        public static string Cancel => L("Cancel", "Abbrechen", "Annuler", "Cancelar", "Annulla", "Cancelar", "Отмена");
        public static string ResetConfirm => L("Reset", "Zurücksetzen", "Réinitialiser", "Reiniciar", "Azzera", "Redefinir", "Сбросить");

        public static string CatStage(int stage, int total) => L(
            $"Stage {stage} of {total}", $"Stufe {stage} von {total}", $"Étape {stage} sur {total}",
            $"Etapa {stage} de {total}", $"Fase {stage} di {total}", $"Etapa {stage} de {total}",
            $"Ступень {stage} из {total}");
        public static string OrderLabel => L("Order", "Auftrag", "Commande", "Pedido", "Ordine", "Pedido", "Заказ");

        public static string BiggestCat(string cat) => L(
            $"Biggest cat: {cat}", $"Größte Katze: {cat}", $"Plus grand chat : {cat}", $"Gato más grande: {cat}",
            $"Gatto più grande: {cat}", $"Maior gato: {cat}", $"Самый большой кот: {cat}");

        public static string BestLine(string best) => L(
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
            "popcat" => L("Pop Cat", "Pop-Katze", "Chat Pop", "Gato Pop", "Gatto Pop", "Gato Pop", "Поп-Кот"),
            "tier_0" => L("Beluga", "Beluga", "Beluga", "Beluga", "Beluga", "Beluga", "Белуга"),
            "tier_1" => L("Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Wi-Wi-Wi", "Ви-Ви-Ви"),
            "tier_2" => L("Huh? Cat", "Huh?-Katze", "Chat Huh?", "Gato Huh?", "Gatto Huh?", "Gato Huh?", "Ась-Кот (Huh?)"),
            "tier_3" => L("OIIA Cat", "OIIA-Katze", "Chat OIIA", "Gato OIIA", "Gatto OIIA", "Gato OIIA", "УИИА-Кот"),
            "tier_4" => L("Pop Cat", "Pop-Katze", "Chat Pop", "Gato Pop", "Gatto Pop", "Gato Pop", "Поп-Кот"),
            "tier_5" => L("Happy Cat", "Happy-Katze", "Chat Happy", "Gato Happy", "Gatto Happy", "Gato Happy", "Хэппи-Кот"),
            "tier_6" => L("Scream Cat", "Schrei-Katze", "Chat Cri", "Gato Grito", "Gatto Urlo", "Gato Grito", "Орущий Кот"),
            "tier_7" => L("Sus Brow", "Sus-Blick", "Chat Sus", "Gato Sus", "Gatto Sus", "Gato Sus", "Кот-Скала"),
            "tier_8" => L("Crying Cat", "Heul-Katze", "Chat qui pleure", "Gato Llorón", "Gatto Piangente", "Gato Chorão", "Плачущий Кот"),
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
            "tier_4" => L("Opens wide: pop, pop, pop!", "Reißt das Maul auf: Pop, Pop, Pop!", "Ouvre grand la bouche : pop, pop, pop !", "Abre la boca: ¡pop, pop, pop!", "Spalanca la bocca: pop, pop, pop!", "Abre a boca: pop, pop, pop!", "Открывает рот: «поп-поп-поп!»"),
            "fold" => L("Folded ears and a soft plush coat.", "Knickohren und weiches Plüschfell.", "Des oreilles pliées et un pelage tout doux.", "Orejas plegadas y pelaje de peluche.", "Orecchie piegate e pelo morbidissimo.", "Orelhas dobradas e pelagem macia.", "Вислые ушки и плюшевая шёрстка."),
            "tier_5" => L("Dapper scarf gentleman: Happy, Happy, Happy!", "Schicker Schal-Gentleman: Happy, Happy, Happy!", "Gentleman en écharpe : Happy, Happy, Happy !", "Caballero con bufanda: ¡Happy, Happy, Happy!", "Gentiluomo con sciarpa: Happy, Happy, Happy!", "Cavalheiro de cachecol: Happy, Happy, Happy!", "Джентльмен в шарфике: «Хэппи, Хэппи, Хэппи!»"),
            "tier_6" => L("144p pure chaos scream: AAAA!", "144p pures Geschrei: AAAA!", "Cri en 144p : AAAA !", "Grito en 144p: ¡AAAA!", "Urlo in 144p: AAAA!", "Grito em 144p: AAAA!", "Крик души в 144p: «АААА!»"),
            "persian" => L("A fluffy cloud with bright eyes.", "Eine flauschige Wolke mit leuchtenden Augen.", "Un nuage de poils aux yeux brillants.", "Una nube peluda de ojos brillantes.", "Una nuvola soffice dagli occhi luminosi.", "Uma nuvem de pelo com olhos brilhantes.", "Пушистое облачко с яркими глазами."),
            "tier_7" => L("Raises one eyebrow — *VINE BOOM!*", "Hebt eine Augenbraue – *VINE BOOM!*", "Lève un sourcil — *VINE BOOM !*", "Levanta una ceja: ¡VINE BOOM!", "Alza un sopracciglio: VINE BOOM!", "Levanta a sobrancelha: VINE BOOM!", "Поднимает одну бровь — *VINE BOOM!*"),
            "popcat" => L("Mouth open, pop!", "Maul auf, pop!", "Bouche ouverte, pop !", "Boca abierta, ¡pop!", "Bocca aperta, pop!", "Boca aberta, pop!", "Открыл рот — «поп!»"),
            "tier_8" => L("Sings in autotune: Meow, meow, meow, meow...", "Singt traurig: Meow, meow, meow, meow...", "Chante tristement : Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Canta triste: Meow, meow, meow...", "Грустно поёт: «Мяу, мяу, мяу, мяу...»"),
            "tier_9" => L("Monday left me broken — zero respect for salad.", "Monday left me broken – null Respekt vor Salat.", "Monday left me broken — zéro respect pour la salade.", "Monday left me broken: odia la ensalada.", "Monday left me broken: odia l'insalata.", "Monday left me broken: odeia salada.", "«Monday left me broken» — максимально осуждает салат."),
            "tier_10" => L("Ultimate jawline! Two Gigachad Cats trigger a Supernova!", "Ultimativer Kiefer! Zwei Gigachads lösen eine Supernova aus!", "Mâchoire ultime ! Deux Gigachads créent une supernova !", "¡Mandíbula legendaria! ¡Dos Gigachads crean una supernova!", "Mascella suprema! Due Gigachad creano una supernova!", "Queixo supremo! Dois Gigachads geram uma supernova!", "Абсолютная челюсть! Два ГигаКота вызывают Сверхновую!"),
            _ => ""
        };

        // --- Paid boosts ---

        public static string BoostShop => L("Boosts", "Boosts", "Boosts", "Boosts", "Boost", "Boosts", "Бусты");
        public static string SecondChance => L("Second chance", "Zweite Chance", "Seconde chance", "Segunda oportunidad", "Seconda chance", "Segunda chance", "Второй шанс");
        public static string SecondChanceHint => L(
            "Remove the top kittens and keep playing? Once per game.", "Die obersten Kätzchen entfernen und weiterspielen? Einmal pro Spiel.",
            "Retirer les chatons du haut et continuer ? Une fois par partie.", "¿Quitar los gatitos de arriba y seguir jugando? Una vez por partida.",
            "Rimuovere i gattini in alto e continuare? Una volta a partita.", "Remover os gatinhos de cima e continuar? Uma vez por partida.",
            "Убрать верхних котят и играть дальше? Один раз за игру.");
        public static string UseSecondChance(int left) => L(
            $"Continue ×{left}", $"Weiter ×{left}", $"Continuer ×{left}", $"Continuar ×{left}", $"Continua ×{left}", $"Continuar ×{left}", $"Продолжить ×{left}");
        public static string EndGame => L("End game", "Spiel beenden", "Terminer", "Terminar", "Termina", "Terminar", "Завершить");

        public static string PackName(BoostPack pack) => pack.ProductId switch
        {
            BoostCatalog.RemovePackId => $"{RemoveSkill} ×{pack.Removes}",
            BoostCatalog.ShakePackId => $"{ShakeSkill} ×{pack.Shakes}",
            BoostCatalog.SecondChancePackId => $"{SecondChance} ×{pack.SecondChances}",
            BoostCatalog.BundleId => L("Boost bundle", "Boost-Paket", "Pack de boosts", "Pack de boosts", "Pacchetto boost", "Pacote de boosts", "Набор бустов"),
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
            BoostStoreStatus.NoProducts => L("The store has no boosts to sell right now. Please try again later.", "Der Store bietet gerade keine Boosts an. Versuch es später noch einmal.", "La boutique ne propose aucun boost pour le moment. Réessaie plus tard.", "La tienda no ofrece boosts ahora mismo. Inténtalo más tarde.", "Lo store non offre boost al momento. Riprova più tardi.", "A loja não tem boosts à venda agora. Tente mais tarde.", "Магазин сейчас не продаёт бусты. Попробуй позже."),
            BoostStoreStatus.Buying => L("Finishing your purchase…", "Kauf wird abgeschlossen…", "Achat en cours…", "Completando la compra…", "Acquisto in corso…", "Concluindo a compra…", "Завершаем покупку…"),
            BoostStoreStatus.WaitingForApproval => L("Waiting for payment approval. Boosts arrive once it is approved.", "Warten auf Zahlungsfreigabe. Die Boosts kommen nach der Freigabe.", "En attente d'approbation du paiement. Les boosts arriveront ensuite.", "Esperando la aprobación del pago. Los boosts llegarán después.", "In attesa di approvazione del pagamento. I boost arriveranno dopo.", "Aguardando aprovação do pagamento. Os boosts chegam depois.", "Ждём подтверждения оплаты. Бусты появятся после него."),
            BoostStoreStatus.PurchaseFailed => L("The purchase did not go through.", "Der Kauf wurde nicht abgeschlossen.", "L'achat n'a pas abouti.", "La compra no se completó.", "L'acquisto non è andato a buon fine.", "A compra não foi concluída.", "Покупка не прошла."),
            BoostStoreStatus.Purchased => L("Thank you! Your boosts are ready.", "Danke! Deine Boosts sind bereit.", "Merci ! Tes boosts sont prêts.", "¡Gracias! Tus boosts están listos.", "Grazie! I tuoi boost sono pronti.", "Obrigado! Seus boosts estão prontos.", "Спасибо! Бусты уже у тебя."),
            _ => ""
        };

        // --- Skills ---

        public static string BuyRemove(int cost) => L(
            $"Remove +1  ·  {cost} paws", $"Entfernen +1  ·  {cost} Pfoten", $"Retrait +1  ·  {cost} pattes",
            $"Quitar +1  ·  {cost} patas", $"Rimuovi +1  ·  {cost} zampe", $"Remover +1  ·  {cost} patas", $"Убрать +1  ·  {cost} лапки");
        public static string RemoveSkill => L("Remove", "Entfernen", "Retirer", "Quitar", "Rimuovi", "Remover", "Убрать");
        public static string ShakeSkill => L("Shake", "Schütteln", "Secouer", "Agitar", "Scuoti", "Agitar", "Взбучка");
        public static string RemoveHint => L(
            "Tap a kitten to remove it", "Tippe ein Kätzchen an", "Touche un chaton pour le retirer", "Toca un gatito para quitarlo", "Tocca un gattino per rimuoverlo", "Toque num gatinho para removê-lo", "Нажми на котёнка, чтобы убрать");
        public static string ChargeLabel(string name, int count) => L(
            $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}", $"{name} ×{count}");
    }
}
