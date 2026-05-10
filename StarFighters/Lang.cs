namespace StarWarsChronicles
{
    public static class Lang
    {
        public static bool IsUA = true;

        public static string Back        => IsUA ? "← НАЗАД"            : "← BACK";
        public static string Skip        => IsUA ? "[ ПРОПУСТИТИ ]"     : "[ SKIP ]";
        public static string Coins       => IsUA ? "🪙 Монети"           : "🪙 Coins";
        public static string Language    => IsUA ? "Мова / Language"    : "Language / Мова";

        public static string NewGame     => IsUA ? "▶  НОВА ГРА"        : "▶  NEW GAME";
        public static string ShipSelect  => IsUA ? "🚀  ВИБІР КОРАБЛЯ"  : "🚀  SELECT SHIP";
        public static string BgSelect    => IsUA ? "🌌  ВИБІР ФОНУ"     : "🌌  SELECT BG";
        public static string Shop        => IsUA ? "🏪  МАГАЗИН"        : "🏪  SHOP";
        public static string Records     => IsUA ? "🏆  РЕКОРДИ"        : "🏆  RECORDS";
        public static string Settings    => IsUA ? "⚙  НАЛАШТУВАННЯ"   : "⚙  SETTINGS";
        public static string HowToPlay   => IsUA ? "❓  ЯК ГРАТИ"       : "❓  HOW TO PLAY";
        public static string Exit        => IsUA ? "✖  ВИЙТИ"           : "✖  EXIT";

        public static string LongTimeAgo => IsUA
            ? "Давним-давно, у далекій-далекій галактиці...."
            : "A long time ago in a galaxy far, far away....";
        public static string Episode     => IsUA ? "ЕПІЗОД  I"          : "EPISODE  I";
        public static string CrawlP1     => IsUA
            ? "Галактична Республіка охоплена хаосом. Темні сили Імперії розпочали масштабну атаку на мирні планети Альянсу."
            : "The Galactic Republic is engulfed in chaos. The dark forces of the Empire have launched a massive assault on the peaceful planets of the Alliance.";
        public static string CrawlP2     => IsUA
            ? "Хоробрий пілот Повстанського Альянсу вирушає в небезпечну місію — знищити ворожий флот та врятувати галактику від темної сторони Сили."
            : "A brave Rebel Alliance pilot sets out on a dangerous mission — to destroy the enemy fleet and save the galaxy from the dark side of the Force.";
        public static string CrawlP3     => IsUA
            ? "Доля мільярдів розумних істот залежить від майстерності одного пілота і його зоряного винищувача..."
            : "The fate of billions of sentient beings depends on the skill of one pilot and his star fighter...";

        public static string SelectShip  => IsUA ? "ВИБІР ЗОРЯНОГО ВИНИЩУВАЧА" : "SELECT STAR FIGHTER";
        public static string SelectBg    => IsUA ? "ВИБІР ЗОРЯНОГО ФОНУ"       : "SELECT BACKGROUND";
        public static string Locked      => IsUA ? "🔒 ЗАБЛОКОВАНО"            : "🔒 LOCKED";

        public static string ShopTitle   => IsUA ? "🏪 МАГАЗИН АЛЬЯНСУ"       : "🏪 ALLIANCE SHOP";
        public static string Buy         => IsUA ? "КУПИТИ"                    : "BUY";
        public static string Purchased   => IsUA ? "✔ КУПЛЕНО"                : "✔ PURCHASED";
        public static string NotEnough   => IsUA ? "Недостатньо монет!"        : "Not enough coins!";
        public static string Bought      => IsUA ? "Придбано!"                 : "Purchased!";

        public static string RecordsTitle => IsUA ? "🏆 ЗАЛА СЛАВИ"           : "🏆 HALL OF FAME";
        public static string NoRecords    => IsUA
            ? "Поки що рекордів немає.\nЗіграй свою першу гру!"
            : "No records yet.\nPlay your first game!";
        public static string Rank         => IsUA ? "Місце" : "Rank";
        public static string Score        => IsUA ? "Рахунок" : "Score";
        public static string Level        => IsUA ? "Рівень" : "Level";
        public static string Ship         => IsUA ? "Корабель" : "Ship";
        public static string Date         => IsUA ? "Дата" : "Date";

        public static string SettingsTitle  => IsUA ? "⚙ НАЛАШТУВАННЯ"        : "⚙ SETTINGS";
        public static string MusicVol       => IsUA ? "Гучність музики:"       : "Music volume:";
        public static string Difficulty     => IsUA ? "Складність:"            : "Difficulty:";
        public static string SoundFX        => IsUA ? "Звукові ефекти"         : "Sound effects";
        public static string ShowFPS        => IsUA ? "Показувати FPS"         : "Show FPS";
        public static string Easy           => IsUA ? "Легко"                  : "Easy";
        public static string Normal         => IsUA ? "Нормально"              : "Normal";
        public static string Hard           => IsUA ? "Важко"                  : "Hard";
        public static string Jedi           => IsUA ? "Джедай"                 : "Jedi";

        public static string ScoreHUD  => IsUA ? "РАХУНОК" : "SCORE";
        public static string LevelHUD  => IsUA ? "РІВЕНЬ"  : "LEVEL";
        public static string HPStr     => IsUA ? "❤ HP"    : "❤ HP";
        public static string ShieldStr => IsUA ? "🛡 ЩИТ"  : "🛡 SHLD";

        public static string Pause       => IsUA ? "⏸ ПАУЗА"              : "⏸ PAUSE";
        public static string Resume      => IsUA ? "▶  ПРОДОВЖИТИ"        : "▶  RESUME";
        public static string Restart     => IsUA ? "🔄  ПОЧАТИ ЗНОВУ"     : "🔄  RESTART";
        public static string MainMenu    => IsUA ? "🏠  ГОЛОВНЕ МЕНЮ"     : "🏠  MAIN MENU";
        public static string GameOver    => IsUA ? "☠ ГРА ЗАКІНЧЕНА"      : "☠ GAME OVER";
        public static string Victory     => IsUA ? "🏆 ПЕРЕМОГА!"         : "🏆 VICTORY!";
        public static string NextLevel   => IsUA ? "▶  НАСТУПНИЙ РІВЕНЬ"  : "▶  NEXT LEVEL";
        public static string FinalScore  => IsUA ? "РАХУНОК"              : "SCORE";
        public static string FinalCoins  => IsUA ? "МОНЕТИ"               : "COINS";

        public static string HowTitle    => IsUA ? "❓ ЯК ГРАТИ"          : "❓ HOW TO PLAY";
        public static string HowControl  => IsUA ? "🎮 КЕРУВАННЯ:"        : "🎮 CONTROLS:";
        public static string HowCtrlTxt  => IsUA
            ? "W/↑ — вгору   S/↓ — вниз\nA/← — вліво   D/→ — вправо\nПРОБІЛ — стріляти   P — пауза"
            : "W/↑ — up   S/↓ — down\nA/← — left   D/→ — right\nSPACE — shoot   P — pause";
        public static string HowGoal     => IsUA ? "🎯 ЦІЛЬ:"             : "🎯 GOAL:";
        public static string HowGoalTxt  => IsUA
            ? "Знищуй ворожі кораблі та збирай монети. Проживи якомога довше!"
            : "Destroy enemy ships and collect coins. Survive as long as possible!";
        public static string HowBonus    => IsUA ? "⚡ БОНУСИ:"           : "⚡ BONUSES:";
        public static string HowBonusTxt => IsUA
            ? "❤ Здоров'я  🛡 Щит  ⚡ Прискорення  💥 Подвійний постріл"
            : "❤ Health  🛡 Shield  ⚡ Speed boost  💥 Double shot";

        public static string ConfirmExit => IsUA ? "Вийти з гри?"        : "Exit the game?";
        public static string Yes         => IsUA ? "Так"                 : "Yes";
        public static string No          => IsUA ? "Ні"                  : "No";
    }
}
