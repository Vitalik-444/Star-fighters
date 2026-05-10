using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace StarWarsChronicles
{
    public partial class MainWindow : Window
    {

        enum GameState { Intro, Menu, ShipSelect, BgSelect, Shop, Records, Settings, HowToPlay, Playing, Paused, GameOver, Victory }
        GameState _state = GameState.Intro;


        Database _db;


        PlayerShip _player;
        ShipData _selectedShip;
        BackgroundData _selectedBg;


        List<EnemyShip>    _enemies    = new();
        List<Bullet>       _bullets    = new();
        List<PowerUp>      _powerUps   = new();
        List<Coin>         _coins      = new();
        List<Explosion>    _explosions = new();
        List<StarParticle> _gameStars  = new();
        List<Ellipse>      _menuStarVisuals = new();


        int _score, _totalCoins, _sessionCoins, _level = 1, _enemiesKilled;
        int _enemiesNeeded = 15;
        string _playerName = "";


        DispatcherTimer _gameTimer, _fpsTimer;


        HashSet<Key> _keys = new();


        List<ShipData>       _ships;
        List<BackgroundData> _backgrounds;
        List<ShopItem>       _shopItems;


        DifficultyLevel _difficulty = DifficultyLevel.Normal;
        bool _soundEffects = true, _showFPS = false, _bossSpawned;


        bool _hasPiercing, _hasAutoRepair, _hasShieldUpgrade, _hasWingmen;
        double _coinMult = 1.0;


        int _frameCount;
        double _fps;


        Random _rng = new();
        int _spawnCooldown;


        DispatcherTimer _menuStarTimer;




        public MainWindow()
        {
            InitializeComponent();
            InitDB();
            InitData();
            KeyDown += Window_KeyDown;
            Deactivated += (_, _) => ClearInput();
            LostKeyboardFocus += (_, _) => ClearInput();
            Loaded += OnLoaded;
        }

        void OnLoaded(object s, RoutedEventArgs e)
        {
            ApplyLanguage();
            StartIntro();
        }




        void InitDB()
        {
            string dbPath = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "StarWarsStarFighters", "game.db");
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dbPath)!);
            _db = new Database(dbPath);
            _totalCoins = 0;
            Lang.IsUA = _db.GetValue("lang", "UA") == "UA";
        }

        string ProfileKey(string suffix) => $"profile:{_playerName}:{suffix}";

        bool IsLoggedIn => !string.IsNullOrWhiteSpace(_playerName);

        void SaveCoins()
        {
            if (IsLoggedIn)
                _db.SetValue(ProfileKey("coins"), _totalCoins.ToString());
        }

        void SavePurchases()
        {
            if (!IsLoggedIn) return;
            var ids = string.Join(",", _shopItems.Where(i => i.IsPurchased).Select(i => i.Id));
            _db.SetValue(ProfileKey("purchases"), ids);
        }

        void SaveProfile()
        {
            SaveCoins();
            SavePurchases();
        }

        void ResetProgress()
        {
            _totalCoins = 0;
            _hasPiercing = false;
            _hasAutoRepair = false;
            _hasShieldUpgrade = false;
            _hasWingmen = false;
            _coinMult = 1.0;

            foreach (var item in _shopItems)
                item.IsPurchased = false;

            foreach (var ship in _ships)
                ship.IsUnlocked = ship.ShopCost == 0;

            foreach (var bg in _backgrounds)
                bg.IsUnlocked = bg.ShopCost == 0 || bg.Type == BackgroundType.Tatooine;

            _selectedShip = _ships.First(s => s.IsUnlocked);
            _selectedBg = _backgrounds.First(b => b.IsUnlocked);
        }

        void LoadProfile(string name)
        {
            _playerName = name.Trim();
            ResetProgress();
            _totalCoins = int.TryParse(_db.GetValue(ProfileKey("coins"), "0"), out int coins) ? coins : 0;

            var purchases = _db.GetValue(ProfileKey("purchases"), "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var item in _shopItems.Where(i => purchases.Contains(i.Id)))
            {
                item.IsPurchased = true;
                item.OnBuy?.Invoke();
            }

            UpdateCoinsDisplay();
            ApplyLanguage();
        }




        void ApplyLanguage()
        {
            _db.SetValue("lang", Lang.IsUA ? "UA" : "EN");

            BtnNewGame.Content    = Lang.NewGame;
            BtnLogin.Content      = IsLoggedIn
                ? (Lang.IsUA ? $"👤 {_playerName}" : $"👤 {_playerName}")
                : (Lang.IsUA ? "👤 УВІЙТИ ЗА НІКОМ" : "👤 LOGIN BY NICK");
            BtnShipSelect.Content = Lang.ShipSelect;
            BtnBgSelect.Content   = Lang.BgSelect;
            BtnShop.Content       = Lang.Shop;
            BtnRecords.Content    = Lang.Records;
            BtnSettings.Content   = Lang.Settings;
            BtnHowToPlay.Content  = Lang.HowToPlay;
            BtnExit.Content       = Lang.Exit;

            LongTimeAgoText.Text  = "A long time ago in a galaxy far, far away....";
            EpisodeText.Text      = "EPISODE I";
            CrawlText1.Text       = "The Galactic Republic is engulfed in chaos. The dark forces of the Empire have launched a massive assault on the peaceful planets of the Alliance.";
            CrawlText2.Text       = "A brave Rebel Alliance pilot sets out on a dangerous mission to destroy the enemy fleet and save the galaxy from the dark side of the Force.";
            CrawlText3.Text       = "The fate of billions of sentient beings depends on the skill of one pilot and his star fighter...";
            SkipIntroBtn.Content  = Lang.Skip;

            ShipSelectTitle.Text  = Lang.SelectShip;
            BgSelectTitle.Text    = Lang.SelectBg;
            ShopTitle.Text        = Lang.ShopTitle;
            RecordsTitle.Text     = Lang.RecordsTitle;
            SettingsTitle.Text    = Lang.SettingsTitle;
            HowToPlayTitle.Text   = Lang.HowTitle;

            BtnBackShip.Content     = Lang.Back;
            BtnBackBg.Content       = Lang.Back;
            BtnBackShop.Content     = Lang.Back;
            BtnBackRecords.Content  = Lang.Back;
            BtnBackSettings.Content = Lang.Back;
            BtnBackHow.Content      = Lang.Back;

            LblDifficulty.Text        = Lang.Difficulty;
            SoundEffectsCheck.Content = Lang.SoundFX;
            ShowFPSCheck.Content      = Lang.ShowFPS;
            LblLang.Text              = Lang.Language;

            DifficultyCombo.Items.Clear();
            DifficultyCombo.Items.Add(new ComboBoxItem { Content = Lang.Easy,   Tag = "Easy" });
            DifficultyCombo.Items.Add(new ComboBoxItem { Content = Lang.Normal, Tag = "Normal" });
            DifficultyCombo.Items.Add(new ComboBoxItem { Content = Lang.Hard,   Tag = "Hard" });
            DifficultyCombo.Items.Add(new ComboBoxItem { Content = Lang.Jedi,   Tag = "Jedi" });
            DifficultyCombo.SelectedIndex = (int)_difficulty;

            PauseTitle.Text      = Lang.Pause;
            BtnResume.Content    = Lang.Resume;
            BtnRestart.Content   = Lang.Restart;
            BtnMenuPause.Content = Lang.MainMenu;

            GameOverTitle.Text   = Lang.GameOver;
            BtnRestartGO.Content = Lang.Restart;
            BtnMenuGO.Content    = Lang.MainMenu;

            VictoryTitle.Text    = Lang.Victory;
            BtnNextLevel.Content = Lang.NextLevel;
            BtnMenuVic.Content   = Lang.MainMenu;

            HPLabel.Text     = Lang.HPStr;
            ShieldLabel.Text = Lang.ShieldStr;

            UpdateCoinsDisplay();
            UpdateHowToPlay();
        }

        void LangUA_Click(object s, RoutedEventArgs e) { Lang.IsUA = true;  ApplyLanguage(); }
        void LangEN_Click(object s, RoutedEventArgs e) { Lang.IsUA = false; ApplyLanguage(); }

        void UpdateHowToPlay()
        {
            HowToPlayContent.Children.Clear();
            AddHowSection(Lang.HowControl,  Lang.HowCtrlTxt,  Colors.Cyan);
            AddHowSection(Lang.HowGoal,     Lang.HowGoalTxt,  Colors.Yellow);
            AddHowSection(Lang.HowBonus,    Lang.HowBonusTxt, Colors.Orange);
        }

        void AddHowSection(string title, string text, Color color)
        {
            HowToPlayContent.Children.Add(new TextBlock
            {
                Text = title, Foreground = new SolidColorBrush(color),
                FontFamily = new FontFamily("Courier New"), FontSize = 16,
                Margin = new Thickness(0, 10, 0, 4)
            });
            HowToPlayContent.Children.Add(new TextBlock
            {
                Text = text, Foreground = Brushes.White,
                FontFamily = new FontFamily("Courier New"), FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            });
        }




        void InitData()
        {
            _ships = new List<ShipData>
            {
                new ShipData(ShipType.XWing,     "X-Wing",                 "Balanced fighter",  "", 100, 5.0, 20,   0, true),
                new ShipData(ShipType.YWing,     "Y-Wing",                 "Heavy bomber",      "", 150, 3.5, 30,   0, true),
                new ShipData(ShipType.AWing,     "A-Wing",                 "Fast interceptor",  "",  70, 7.5, 15,   0, true),
                new ShipData(ShipType.Falcon,    "Millennium Falcon",      "Han Solo's legend", "", 12000, 5.5, 18, 500, false),
                new ShipData(ShipType.TieFighter,"TIE Fighter (captured)", "Ultimate speed",    "",  80, 8.0, 12, 800, false),
            };

            _backgrounds = new List<BackgroundData>
            {
                new BackgroundData(BackgroundType.Space,     "Deep Space", "", 0,   true),
                new BackgroundData(BackgroundType.Tatooine,  "Tatooine",   "images/Tatooin.png", 200, true),
                new BackgroundData(BackgroundType.Hoth,      "Hoth",       "images/Hot.png", 200, false),
                new BackgroundData(BackgroundType.Coruscant, "Naboo",      "images/Nabu.png", 300, false),
                new BackgroundData(BackgroundType.Nebula,    "Mustafar",   "images/Mustafar.png", 400, false),
            };

            _selectedShip = _ships[0];
            _selectedBg   = _backgrounds[0];

            _shopItems = new List<ShopItem>
            {
                new ShopItem("piercing",     "Piercing Lasers",     "Shoot through multiple enemies", "🔫", 300) { OnBuy = () => _hasPiercing = true },
                new ShopItem("autorepair",   "Auto Repair",         "Slowly restores HP in battle",   "🔧", 400) { OnBuy = () => _hasAutoRepair = true },
                new ShopItem("shield_up",    "Shield Upgrade",      "Doubles shield capacity",        "🛡", 350) { OnBuy = () => { _hasShieldUpgrade = true; if (_player!=null) _player.MaxShieldHP=200; } },
                new ShopItem("coin_magnet",  "Coin Magnet",         "Doubles coins collected",        "🧲", 500) { OnBuy = () => _coinMult = 2.0 },
                new ShopItem("wingmen",      "Escort Droids",       "Two escort droids",              "👾", 700) { OnBuy = () => _hasWingmen = true },
                new ShopItem("health_pack",  "Health Pack",         "Restores 50 HP immediately",     "❤", 150) { OnBuy = () => { if(_player!=null) _player.HP=Math.Min(_player.MaxHP,_player.HP+50); } },
                new ShopItem("ship_falcon",  "Unlock Falcon",       "Millennium Falcon",              "🚀", 500) { OnBuy = () => _ships.First(s=>s.Type==ShipType.Falcon).IsUnlocked=true },
                new ShopItem("ship_tie",     "Unlock TIE Fighter",  "Captured TIE Fighter",           "⚡", 800) { OnBuy = () => _ships.First(s=>s.Type==ShipType.TieFighter).IsUnlocked=true },
                new ShopItem("bg_hoth",      "Unlock Hoth BG",      "Snowy planet background",        "❄", 200) { OnBuy = () => _backgrounds.First(b=>b.Type==BackgroundType.Hoth).IsUnlocked=true },
                new ShopItem("bg_naboo",     "Unlock Naboo BG",     "Green planet background",        "🌿", 300) { OnBuy = () => _backgrounds.First(b=>b.Type==BackgroundType.Coruscant).IsUnlocked=true },
                new ShopItem("bg_mustafar",  "Unlock Mustafar BG",  "Lava planet background",         "🌋", 400) { OnBuy = () => _backgrounds.First(b=>b.Type==BackgroundType.Nebula).IsUnlocked=true },
            };
        }









        void StartIntro()
        {
            PlayIntroMusic();
            _state = GameState.Intro;
            _state = GameState.Intro;
            IntroScreen.Visibility = Visibility.Visible;
            BuildStarField(StarsCanvas, 250, animate: true);


            LongTimeAgoText.Opacity  = 0;
            TitleLogoGrid.Opacity    = 0;
            TitleLogoGrid.Visibility = Visibility.Collapsed;
            CrawlGrid.Opacity        = 0;
            SkipIntroBtn.Opacity     = 0;
            SkipIntroBtn.Content     = Lang.Skip;


            var skipFade = new DoubleAnimation(0, 0.8, new Duration(TimeSpan.FromSeconds(0.8)));
            skipFade.BeginTime = TimeSpan.FromSeconds(1.0);
            SkipIntroBtn.BeginAnimation(OpacityProperty, skipFade);


            var fadeIn = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(1.2)));
            fadeIn.Completed += (_, _) =>
            {

                var holdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
                holdTimer.Tick += (s2, _) =>
                {
                    holdTimer.Stop();
                    var fadeOut = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromSeconds(0.8)));
                    fadeOut.Completed += (_, _) => Intro_Phase2_Logo();
                    LongTimeAgoText.BeginAnimation(OpacityProperty, fadeOut);
                };
                holdTimer.Start();
            };
            LongTimeAgoText.BeginAnimation(OpacityProperty, fadeIn);
        }


        void Intro_Phase2_Logo()
        {
            TitleLogoGrid.RenderTransformOrigin = new Point(0.5, 0.5);
            TitleLogoGrid.RenderTransform       = new ScaleTransform(1.0, 1.0);
            TitleLogoGrid.Visibility            = Visibility.Visible;
            TitleLogoGrid.Opacity               = 0;

            var fadeIn = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(0.8)));
            fadeIn.Completed += (_, _) =>
            {

                var holdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.8) };
                holdTimer.Tick += (_, _) =>
                {
                    holdTimer.Stop();

                    var scale = (ScaleTransform)TitleLogoGrid.RenderTransform;


                    var sx = new DoubleAnimation(1.0, 0.04, new Duration(TimeSpan.FromSeconds(2.0)))
                        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                    var sy = new DoubleAnimation(1.0, 0.04, new Duration(TimeSpan.FromSeconds(2.0)))
                        { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn } };
                    var fo = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromSeconds(0.8)))
                        { BeginTime = TimeSpan.FromSeconds(1.4) };

                    fo.Completed += (_, _) =>
                    {
                        TitleLogoGrid.Visibility = Visibility.Collapsed;
                        Intro_Phase3_Crawl();
                    };

                    scale.BeginAnimation(ScaleTransform.ScaleXProperty, sx);
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty, sy);
                    TitleLogoGrid.BeginAnimation(OpacityProperty, fo);
                };
                holdTimer.Start();
            };
            TitleLogoGrid.BeginAnimation(OpacityProperty, fadeIn);
        }


        void Intro_Phase3_Crawl()
        {
            CrawlGrid.Opacity = 1;
            CrawlPanel.Opacity = 0;


            Dispatcher.BeginInvoke(new Action(() =>
            {
                CrawlPanel.UpdateLayout();
                CrawlGrid.UpdateLayout();

                double windowH = ActualHeight > 0 ? ActualHeight : 768;
                double startY  = windowH * 0.86;
                double panelH  = CrawlPanel.ActualHeight;
                double endY    = -panelH * 0.48;

                CrawlPanel.RenderTransformOrigin = new Point(0.5, 0.18);
                var tg = new TransformGroup();
                var skew = new SkewTransform(-7, 0);
                var scale = new ScaleTransform(1.75, 1.75);
                var translate = new TranslateTransform(0, startY);
                tg.Children.Add(skew);
                tg.Children.Add(scale);
                tg.Children.Add(translate);
                CrawlPanel.RenderTransform = tg;


                double durationSec = 24.0;

                var crawlAnim = new DoubleAnimation(
                    startY, endY,
                    new Duration(TimeSpan.FromSeconds(durationSec)))
                { EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn } };
                var scaleAnim = new DoubleAnimation(
                    1.75, 0.16,
                    new Duration(TimeSpan.FromSeconds(durationSec)))
                { EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn } };
                var opacityAnim = new DoubleAnimationUsingKeyFrames();
                opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.8)))
                { EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } });
                opacityAnim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(durationSec * 0.70))));
                opacityAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(durationSec * 0.98)))
                { EasingFunction = new SineEase { EasingMode = EasingMode.EaseIn } });
                crawlAnim.Completed += (_, _) => FinishIntro();
                translate.BeginAnimation(TranslateTransform.YProperty, crawlAnim);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                CrawlPanel.BeginAnimation(OpacityProperty, opacityAnim);

            }), System.Windows.Threading.DispatcherPriority.Render);
        }


        void FinishIntro()
        {

            LongTimeAgoText.BeginAnimation(OpacityProperty, null);
            TitleLogoGrid.BeginAnimation(OpacityProperty, null);
            CrawlPanel.BeginAnimation(OpacityProperty, null);
            CrawlPanel.Opacity = 1;
            CrawlPanel.RenderTransform = null;

            IntroScreen.Visibility = Visibility.Collapsed;
            ShowMainMenu();
        }

        void SkipIntro_Click(object s, RoutedEventArgs e) => FinishIntro();

        void PlayIntroMusic()
        {
            try
            {
                string musicPath = System.IO.Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Star Wars Main Theme (Full).mp3");

                if (System.IO.File.Exists(musicPath))
                {
                    IntroMusic.Source = new Uri(musicPath, UriKind.Absolute);
                    IntroMusic.Play();
                }
            }
            catch { }
        }

        void StopIntroMusic()
        {
            try
            {

                var fadeOut = new DoubleAnimation(
                    IntroMusic.Volume, 0,
                    new Duration(TimeSpan.FromSeconds(1.5)));
                fadeOut.Completed += (_, _) => IntroMusic.Stop();
                IntroMusic.BeginAnimation(MediaElement.VolumeProperty, fadeOut);
            }
            catch { }
        }



        void ShowMainMenu()
        {
            StopIntroMusic();
            _state = GameState.Menu;
            HideAll();
            MainMenuScreen.Visibility = Visibility.Visible;
            _state = GameState.Menu;
            HideAll();
            MainMenuScreen.Visibility = Visibility.Visible;
            BuildStarField(MenuStarsCanvas, 180, animate: true);
            UpdateCoinsDisplay();

            var anim = new DoubleAnimation(0, 1, new Duration(TimeSpan.FromSeconds(0.7)));
            MainMenuScreen.BeginAnimation(OpacityProperty, anim);
        }

        void UpdateCoinsDisplay()
        {
            string player = IsLoggedIn ? _playerName : (Lang.IsUA ? "Гість" : "Guest");
            CoinsMenuText.Text = $"{player} · {Lang.Coins}: {_totalCoins}";
            if (ShopCoinsText != null) ShopCoinsText.Text = $"{Lang.Coins}: {_totalCoins}";
        }

        void HideAll()
        {
            StopIntroMusic();
            ClearInput();
            foreach (var g in new FrameworkElement[] {
                IntroScreen, MainMenuScreen, ShipSelectScreen, BackgroundSelectScreen,
                ShopScreen, RecordsScreen, SettingsScreen, HowToPlayScreen,
                GameScreen, PauseScreen, GameOverScreen, VictoryScreen })
                g.Visibility = Visibility.Collapsed;

            _menuStarTimer?.Stop();
        }

        void NewGame_Click(object s, RoutedEventArgs e)          => StartGame();
        void Login_Click(object s, RoutedEventArgs e)
        {
            var nick = AskNickname();
            if (string.IsNullOrWhiteSpace(nick)) return;
            LoadProfile(nick);
            MessageBox.Show(
                Lang.IsUA
                    ? $"Профіль \"{_playerName}\" завантажено."
                    : $"Profile \"{_playerName}\" loaded.",
                Lang.IsUA ? "Профіль" : "Profile");
            ShowMainMenu();
        }
        void ShipSelect_Click(object s, RoutedEventArgs e)       => ShowShipSelect();
        void BackgroundSelect_Click(object s, RoutedEventArgs e) => ShowBgSelect();
        void Shop_Click(object s, RoutedEventArgs e)             => ShowShop();
        void Records_Click(object s, RoutedEventArgs e)          => ShowRecords();
        void Settings_Click(object s, RoutedEventArgs e)         => ShowSettings();
        void HowToPlay_Click(object s, RoutedEventArgs e)        => ShowHowToPlay();
        void BackToMenu_Click(object s, RoutedEventArgs e)       => ShowMainMenu();
        void ExitGame_Click(object s, RoutedEventArgs e)
        {
            ClearInput();
            if (MessageBox.Show(Lang.ConfirmExit, "Star Wars", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                Application.Current.Shutdown();
        }

        string AskNickname()
        {
            var dialog = new Window
            {
                Title = Lang.IsUA ? "Вхід" : "Login",
                Width = 360,
                Height = 170,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(5, 5, 18))
            };

            var panel = new StackPanel { Margin = new Thickness(18) };
            panel.Children.Add(new TextBlock
            {
                Text = Lang.IsUA ? "Введи нік:" : "Enter nickname:",
                Foreground = Brushes.Gold,
                FontFamily = new FontFamily("Courier New"),
                FontSize = 15,
                Margin = new Thickness(0, 0, 0, 8)
            });

            var input = new TextBox
            {
                Text = _playerName,
                FontFamily = new FontFamily("Courier New"),
                FontSize = 16,
                MaxLength = 24,
                Margin = new Thickness(0, 0, 0, 14)
            };
            panel.Children.Add(input);

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var ok = new Button { Content = "OK", Width = 80, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
            var cancel = new Button { Content = Lang.IsUA ? "Скасувати" : "Cancel", Width = 100, IsCancel = true };
            ok.Click += (_, _) => dialog.DialogResult = true;
            buttons.Children.Add(ok);
            buttons.Children.Add(cancel);
            panel.Children.Add(buttons);

            dialog.Content = panel;
            input.SelectAll();
            input.Focus();

            return dialog.ShowDialog() == true ? input.Text.Trim() : "";
        }




        void ShowShipSelect()
        {
            _state = GameState.ShipSelect;
            HideAll();
            ShipSelectScreen.Visibility = Visibility.Visible;
            BuildStarField(ShipStarsCanvas, 120);
            ShipList.Items.Clear();
            foreach (var s in _ships) ShipList.Items.Add(CreateShipCard(s));
        }

        FrameworkElement CreateShipCard(ShipData ship)
        {
            bool sel = ship == _selectedShip;
            var border = new Border
            {
                Width = 210, Height = 360, Margin = new Thickness(10),
                BorderBrush = sel ? Brushes.Yellow : (ship.IsUnlocked ? new SolidColorBrush(Color.FromRgb(60,60,80)) : Brushes.DarkRed),
                BorderThickness = new Thickness(sel ? 2.5 : 1.5),
                Background = new SolidColorBrush(Color.FromArgb(200, 8, 8, 25)),
                CornerRadius = new CornerRadius(10),
                Cursor = Cursors.Hand
            };
            if (sel) border.Effect = new DropShadowEffect { Color = Colors.Yellow, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.7 };

            var panel = new StackPanel { Margin = new Thickness(10) };
            panel.Children.Add(DrawShip(ship.Type, 190, 120));
            panel.Children.Add(new TextBlock
            {
                Text = ship.Name, Foreground = Brushes.Yellow,
                FontFamily = new FontFamily("Courier New"), FontSize = 14, FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 6, 0, 3)
            });
            panel.Children.Add(new TextBlock
            {
                Text = ship.Description,
                Foreground = Brushes.LightGray,
                FontFamily = new FontFamily("Courier New"),
                FontSize = 11,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 6)
            });

            var statsGrid = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            statsGrid.ColumnDefinitions.Add(new ColumnDefinition());
            AddStatBar(statsGrid, 0, "❤", ship.MaxHP, 200, Colors.OrangeRed);
            AddStatBar(statsGrid, 1, "⚡", (int)(ship.Speed*10), 90, Colors.Cyan);
            panel.Children.Add(statsGrid);
            var detailsBorder = new Border
            {
                Margin = new Thickness(0, 8, 0, 0),
                Padding = new Thickness(8, 6, 8, 6),
                BorderBrush = new SolidColorBrush(Color.FromRgb(55, 75, 110)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromArgb(140, 10, 18, 34))
            };
            var detailsPanel = new StackPanel();
            detailsPanel.Children.Add(CreateShipStatRow("HP", ship.MaxHP.ToString(), Color.FromRgb(255, 120, 120)));
            detailsPanel.Children.Add(CreateShipStatRow("SPEED", ship.Speed.ToString("0.0"), Color.FromRgb(110, 220, 255)));
            detailsPanel.Children.Add(CreateShipStatRow("FIRE RATE", ship.FireRate.ToString(), Color.FromRgb(255, 215, 120)));
            detailsBorder.Child = detailsPanel;
            panel.Children.Add(detailsBorder);

            if (!ship.IsUnlocked)
                panel.Children.Add(new TextBlock
                {
                    Text = $"🔒 {ship.ShopCost} 🪙",
                    Foreground = Brushes.Red, FontFamily = new FontFamily("Courier New"),
                    FontSize = 13, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 6, 0, 0)
                });
            else if (sel)
                panel.Children.Add(new TextBlock
                {
                    Text = "✔ SELECTED", Foreground = Brushes.LightGreen,
                    FontFamily = new FontFamily("Courier New"), FontSize = 12,
                    TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 4, 0, 0)
                });

            border.Child = panel;
            border.MouseLeftButtonDown += (_, _) =>
            {
                if (!ship.IsUnlocked) { MessageBox.Show($"{Lang.Locked}\n{ship.ShopCost} 🪙"); return; }
                _selectedShip = ship; ShowShipSelect();
            };
            return border;
        }

        void AddStatBar(Grid grid, int row, string icon, int val, int max, Color color)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2) };
            sp.Children.Add(new TextBlock { Text = icon, FontSize = 12, Foreground = new SolidColorBrush(color) });
            sp.Children.Add(new ProgressBar
            {
                Width = 60, Height = 8, Maximum = max, Value = val,
                Foreground = new SolidColorBrush(color), Background = new SolidColorBrush(Color.FromRgb(30,30,30)),
                Margin = new Thickness(3, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetRow(sp, row);
            grid.Children.Add(sp);
        }

        UIElement CreateShipStatRow(string label, string value, Color valueColor)
        {
            var row = new Grid { Margin = new Thickness(0, 1, 0, 1) };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var l = new TextBlock
            {
                Text = label,
                Foreground = new SolidColorBrush(Color.FromRgb(160, 180, 210)),
                FontFamily = new FontFamily("Courier New"),
                FontSize = 10
            };
            var v = new TextBlock
            {
                Text = value,
                Foreground = new SolidColorBrush(valueColor),
                FontFamily = new FontFamily("Courier New"),
                FontWeight = FontWeights.Bold,
                FontSize = 11
            };
            Grid.SetColumn(v, 1);
            row.Children.Add(l);
            row.Children.Add(v);
            return row;
        }




        void ShowBgSelect()
        {
            _state = GameState.BgSelect;
            HideAll();
            BackgroundSelectScreen.Visibility = Visibility.Visible;
            BuildStarField(BgStarsCanvas, 120);
            BackgroundList.Items.Clear();
            foreach (var bg in _backgrounds) BackgroundList.Items.Add(CreateBgCard(bg));
        }

        FrameworkElement CreateBgCard(BackgroundData bg)
        {
            bool sel = bg == _selectedBg;
            var border = new Border
            {
                Width = 170, Height = 130, Margin = new Thickness(10),
                BorderBrush = sel ? Brushes.Yellow : (bg.IsUnlocked ? new SolidColorBrush(Color.FromRgb(60,60,80)) : Brushes.DarkRed),
                BorderThickness = new Thickness(sel ? 2.5 : 1.5),
                Background = BuildBgPreview(bg.Type),
                CornerRadius = new CornerRadius(8), Cursor = Cursors.Hand
            };
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 6) };
            panel.Children.Add(new TextBlock
            {
                Text = bg.Name, Foreground = Brushes.Yellow,
                FontFamily = new FontFamily("Courier New"), FontSize = 13,
                TextAlignment = TextAlignment.Center,
                Background = new SolidColorBrush(Color.FromArgb(160, 0, 0, 0))
            });
            if (!bg.IsUnlocked)
                panel.Children.Add(new TextBlock
                {
                    Text = $"🔒 {bg.ShopCost} 🪙", Foreground = Brushes.Red,
                    FontFamily = new FontFamily("Courier New"), FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    Background = new SolidColorBrush(Color.FromArgb(160, 0, 0, 0))
                });
            border.Child = panel;
            border.MouseLeftButtonDown += (_, _) =>
            {
                if (!bg.IsUnlocked) { MessageBox.Show($"{Lang.Locked}\n{bg.ShopCost} 🪙"); return; }
                _selectedBg = bg; ShowBgSelect();
            };
            return border;
        }

        Brush BuildBgPreview(BackgroundType t) => t switch
        {
            BackgroundType.Tatooine  => ImageBrushFromResource("images/Tatooin.png"),
            BackgroundType.Hoth      => ImageBrushFromResource("images/Hot.png"),
            BackgroundType.Coruscant => ImageBrushFromResource("images/Nabu.png"),
            BackgroundType.Nebula    => ImageBrushFromResource("images/Mustafar.png"),
            _ => new LinearGradientBrush(Colors.Black, Color.FromRgb(5,5,25), 90)
        };

        ImageBrush ImageBrushFromResource(string path)
        {
            var image = new BitmapImage(new Uri($"pack://application:,,,/{path}", UriKind.Absolute));
            var brush = new ImageBrush(image)
            {
                Stretch = Stretch.UniformToFill,
                AlignmentX = AlignmentX.Center,
                AlignmentY = AlignmentY.Center
            };
            RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.LowQuality);
            return brush;
        }




        void ShowShop()
        {
            _state = GameState.Shop;
            HideAll();
            ShopScreen.Visibility = Visibility.Visible;
            BuildStarField(ShopStarsCanvas, 100);
            ShopCoinsText.Text = $"{Lang.Coins}: {_totalCoins}";
            ShopItemsList.Items.Clear();
            foreach (var item in _shopItems) ShopItemsList.Items.Add(CreateShopCard(item));
        }

        FrameworkElement CreateShopCard(ShopItem item)
        {
            bool canAfford = _totalCoins >= item.Cost;
            var border = new Border
            {
                Width = 190, Height = 185, Margin = new Thickness(10),
                BorderBrush = item.IsPurchased ? Brushes.LightGreen : (canAfford ? new SolidColorBrush(Color.FromRgb(60,60,80)) : Brushes.DarkRed),
                BorderThickness = new Thickness(1.5),
                Background = new SolidColorBrush(Color.FromArgb(200, 8, 8, 25)),
                CornerRadius = new CornerRadius(10)
            };
            var panel = new StackPanel { Margin = new Thickness(12) };
            panel.Children.Add(new TextBlock { Text = item.Emoji, FontSize = 30, TextAlignment = TextAlignment.Center });
            panel.Children.Add(new TextBlock
            {
                Text = item.Name, Foreground = Brushes.Yellow,
                FontFamily = new FontFamily("Courier New"), FontSize = 13, FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 3)
            });
            panel.Children.Add(new TextBlock
            {
                Text = item.Description, Foreground = Brushes.LightBlue,
                FontFamily = new FontFamily("Courier New"), FontSize = 10,
                TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 8)
            });
            if (item.IsPurchased)
                panel.Children.Add(new TextBlock
                {
                    Text = Lang.Purchased, Foreground = Brushes.LightGreen,
                    FontFamily = new FontFamily("Courier New"), FontSize = 13, TextAlignment = TextAlignment.Center
                });
            else
            {
                var btn = new Button
                {
                    Content = $"🪙 {item.Cost}  {Lang.Buy}",
                    Background = canAfford ? new SolidColorBrush(Color.FromArgb(180, 50, 50, 0)) : Brushes.DarkRed,
                    Foreground = Brushes.Yellow, FontFamily = new FontFamily("Courier New"), FontSize = 12,
                    BorderBrush = Brushes.Yellow, BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 4, 8, 4), Cursor = Cursors.Hand, IsEnabled = canAfford
                };
                btn.Click += (_, _) => BuyItem(item);
                panel.Children.Add(btn);
            }
            border.Child = panel;
            return border;
        }

        void BuyItem(ShopItem item)
        {
            if (_totalCoins < item.Cost) { MessageBox.Show(Lang.NotEnough); return; }
            ClearInput();
            _totalCoins -= item.Cost;
            item.IsPurchased = true;
            item.OnBuy?.Invoke();
            SaveProfile();
            MessageBox.Show($"{item.Emoji} {item.Name}\n{Lang.Bought}", Lang.Bought);
            ShowShop();
        }




        void ShowRecords()
        {
            _state = GameState.Records;
            HideAll();
            RecordsScreen.Visibility = Visibility.Visible;
            RecordsList.Items.Clear();

            var scores = _db.GetTopScores(15);
            var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            AddRecordCol(header, new[] { "#", Lang.Score, Lang.Level, Lang.Ship, Lang.Coins, Lang.Date },
                new[] { 40.0, 100.0, 70.0, 120.0, 80.0, 130.0 }, Colors.Yellow, 14, FontWeights.Bold);
            RecordsList.Items.Add(header);
            RecordsList.Items.Add(new Separator { Background = new SolidColorBrush(Color.FromRgb(50,50,50)), Margin = new Thickness(0,2,0,4) });

            if (scores.Count == 0)
            {
                RecordsList.Items.Add(new TextBlock
                {
                    Text = Lang.NoRecords, Foreground = Brushes.Gray,
                    FontFamily = new FontFamily("Courier New"), FontSize = 15,
                    TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 20, 0, 0)
                });
                return;
            }

            int rank = 1;
            foreach (var hs in scores)
            {
                var rowColor = rank == 1 ? Colors.Yellow : rank == 2 ? Colors.Silver : rank == 3 ? Colors.Goldenrod : Colors.LightGray;
                string medal = rank == 1 ? "🥇" : rank == 2 ? "🥈" : rank == 3 ? "🥉" : $"#{rank}";
                var row = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                AddRecordCol(row,
                    new[] { medal, hs.Score.ToString("D6"), hs.Level.ToString(), hs.ShipName, hs.Coins.ToString(), hs.DateStr },
                    new[] { 40.0, 100.0, 70.0, 120.0, 80.0, 130.0 }, rowColor, 13);
                RecordsList.Items.Add(row);
                rank++;
            }
        }

        void AddRecordCol(Grid grid, string[] texts, double[] widths, Color color, int size, FontWeight? fw = null)
        {
            for (int i = 0; i < widths.Length; i++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[i]) });
            for (int i = 0; i < texts.Length; i++)
            {
                var tb = new TextBlock
                {
                    Text = texts[i], Foreground = new SolidColorBrush(color),
                    FontFamily = new FontFamily("Courier New"), FontSize = size,
                    TextAlignment = TextAlignment.Left, Padding = new Thickness(4, 0, 0, 0)
                };
                if (fw.HasValue) tb.FontWeight = fw.Value;
                Grid.SetColumn(tb, i);
                grid.Children.Add(tb);
            }
        }




        void ShowSettings()  { _state = GameState.Settings;  HideAll(); SettingsScreen.Visibility  = Visibility.Visible; }
        void ShowHowToPlay() { _state = GameState.HowToPlay; HideAll(); HowToPlayScreen.Visibility = Visibility.Visible; }

        void DifficultyCombo_SelectionChanged(object s, SelectionChangedEventArgs e)
        {
            if (DifficultyCombo.SelectedItem is ComboBoxItem item)
                _difficulty = item.Tag?.ToString() switch
                {
                    "Easy" => DifficultyLevel.Easy,
                    "Hard" => DifficultyLevel.Hard,
                    "Jedi" => DifficultyLevel.Jedi,
                    _      => DifficultyLevel.Normal
                };
        }

        void SoundCheck_Changed(object s, RoutedEventArgs e) => _soundEffects = SoundEffectsCheck.IsChecked == true;
        void FPSCheck_Changed(object s, RoutedEventArgs e)
        {
            _showFPS = ShowFPSCheck.IsChecked == true;
            if (FPSText != null) FPSText.Visibility = _showFPS ? Visibility.Visible : Visibility.Collapsed;
        }




        void StartGame()
        {
            HideAll();
            GameScreen.Visibility = Visibility.Visible;
            _state = GameState.Playing;

            _player = new PlayerShip(_selectedShip);
            _player.X = 80; _player.Y = 300;
            if (_hasShieldUpgrade) _player.MaxShieldHP = 200;

            _score=0; _sessionCoins=0; _level=1; _enemiesKilled=0; _enemiesNeeded=15;
            _enemies.Clear(); _bullets.Clear(); _powerUps.Clear();
            _coins.Clear(); _explosions.Clear(); _gameStars.Clear();
            _bossSpawned = false;
            ObjectsCanvas.Children.Clear();
            GameStarsCanvas.Children.Clear();

            SetGameBackground();
            BuildScrollingStars();

            _gameTimer?.Stop();
            _gameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _gameTimer.Tick += GameTick;
            _gameTimer.Start();

            _fpsTimer?.Stop();
            _fpsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _fpsTimer.Tick += (_, _) =>
            {
                _fps = _frameCount;
                _frameCount = 0;
                FPSText.Text = $"FPS: {_fps:F0}";
            };
            _fpsTimer.Start();

            GameCanvas.Focus();
            PlayIntroAnimation();
            ApplyLanguage();
        }

        void SetGameBackground()
        {
            GameCanvas.Background = _selectedBg.Type switch
            {
                BackgroundType.Tatooine  => ImageBrushFromResource("images/Tatooin.png"),
                BackgroundType.Hoth      => ImageBrushFromResource("images/Hot.png"),
                BackgroundType.Coruscant => ImageBrushFromResource("images/Nabu.png"),
                BackgroundType.Nebula    => ImageBrushFromResource("images/Mustafar.png"),
                _ => new LinearGradientBrush(Colors.Black, Color.FromRgb(3,3,15), 90)
            };
        }

        void BuildScrollingStars()
        {
            for (int i = 0; i < 90; i++)
            {
                double size  = _rng.NextDouble() * 2.5 + 0.4;
                byte   bright = (byte)_rng.Next(120, 255);
                var color = _selectedBg.Type == BackgroundType.Hoth
                    ? Color.FromArgb(bright, 200, 220, 255)
                    : Color.FromArgb(bright, 255, 255, 255);

                var el = new Ellipse { Width = size, Height = size, Fill = new SolidColorBrush(color) };
                double x = _rng.NextDouble() * 960;
                double y = _rng.NextDouble() * 680;
                Canvas.SetLeft(el, x);
                Canvas.SetTop(el, y);
                GameStarsCanvas.Children.Add(el);
                _gameStars.Add(new StarParticle { X=x, Y=y, Speed=_rng.NextDouble()*1.8+0.3, Size=size, Visual=el });
            }
        }

        void PlayIntroAnimation()
        {
            _player.Visual = DrawShip(_selectedShip.Type, (int)_player.Width, (int)_player.Height);
            Canvas.SetLeft(_player.Visual, -120);
            Canvas.SetTop(_player.Visual, _player.Y);
            ObjectsCanvas.Children.Add(_player.Visual);

            var anim = new DoubleAnimation(-120, _player.X, new Duration(TimeSpan.FromSeconds(1.2)))
                { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            anim.Completed += (_, _) => ShowMsg(Lang.IsUA ? "СИЛА З ТОБОЮ!" : "MAY THE FORCE BE WITH YOU!", 1800);
            _player.Visual.BeginAnimation(Canvas.LeftProperty, anim);
        }




        void GameTick(object s, EventArgs e)
        {
            if (_state != GameState.Playing) return;
            _frameCount++;
            ProcessInput(); UpdatePlayer(); UpdateBullets();
            SpawnEnemies(); UpdateEnemies();
            UpdatePowerUps(); UpdateCoins(); UpdateExplosions();
            ScrollStars(); CheckCollisions(); AutoRepair();
            UpdateHUD(); CheckLevelUp();
        }

        void ProcessInput()
        {
            double spd = _player.Speed * _player.SpeedMultiplier;
            if (_keys.Contains(Key.Left)  || _keys.Contains(Key.A)) _player.X = Math.Max(0, _player.X - spd);
            if (_keys.Contains(Key.Right) || _keys.Contains(Key.D)) _player.X = Math.Min(960 - _player.Width,  _player.X + spd);
            if (_keys.Contains(Key.Up)    || _keys.Contains(Key.W)) _player.Y = Math.Max(0, _player.Y - spd);
            if (_keys.Contains(Key.Down)  || _keys.Contains(Key.S)) _player.Y = Math.Min(680 - _player.Height, _player.Y + spd);
            if (_keys.Contains(Key.Space)) TryShoot();
        }

        void UpdatePlayer()
        {
            _player.UpdatePosition();
            if (_player.FireCooldown > 0) _player.FireCooldown--;
            if (_player.IsInvincible) { _player.InvincibleTimer--; if (_player.InvincibleTimer <= 0) _player.IsInvincible = false; }
            if (_player.SpeedTimer > 0)     { _player.SpeedTimer--;     if (_player.SpeedTimer == 0)     _player.SpeedMultiplier = 1.0; }
            if (_player.DoubleShotTimer > 0){ _player.DoubleShotTimer--; if (_player.DoubleShotTimer == 0) _player.HasDoubleShot = false; }
        }

        void TryShoot()
        {
            if (_player.FireCooldown > 0) return;
            _player.FireCooldown = _player.FireRate;
            SpawnBullet(_player.X + _player.Width, _player.Y + _player.Height/2 - 2, 13, 0, true);
            if (_player.HasDoubleShot)
            {
                SpawnBullet(_player.X + _player.Width, _player.Y + 8,                13, -1.2, true);
                SpawnBullet(_player.X + _player.Width, _player.Y + _player.Height - 8, 13,  1.2, true);
            }
        }

        void SpawnBullet(double x, double y, double sx, double sy, bool isPlayer)
        {
            if (_bullets.Count > 90) return;
            var b = new Bullet(x, y, sx, sy, isPlayer);
            UIElement vis;
            if (isPlayer)
                vis = new Rectangle { Width=b.Width, Height=b.Height, RadiusX=3, RadiusY=3,
                    Fill = new LinearGradientBrush(Colors.White, Colors.Cyan, 0),
                    Effect = new DropShadowEffect { Color=Colors.Cyan, BlurRadius=10, ShadowDepth=0, Opacity=0.9 } };
            else
                vis = new Rectangle { Width=b.Width, Height=b.Height, RadiusX=2, RadiusY=2,
                    Fill = new LinearGradientBrush(Colors.LightGreen, Colors.Green, 0),
                    Effect = new DropShadowEffect { Color=Colors.Green, BlurRadius=8, ShadowDepth=0, Opacity=0.8 } };

            b.Visual = vis;
            Canvas.SetLeft(vis, x); Canvas.SetTop(vis, y);
            ObjectsCanvas.Children.Add(vis);
            _bullets.Add(b);
        }

        void UpdateBullets()
        {
            foreach (var b in _bullets.ToList())
            {
                b.X += b.SpeedX; b.Y += b.SpeedY;
                b.UpdatePosition();
                if (b.X > 980 || b.X < -30 || b.Y < -10 || b.Y > 690)
                { b.IsAlive = false; Remove(b); }
            }
            _bullets.RemoveAll(b => !b.IsAlive);
        }

        void SpawnEnemies()
        {
            if (_spawnCooldown-- > 0) return;
            int activeLimit = 4 + Math.Min(_level, 5);
            if (_enemies.Count(e => e.IsAlive) >= activeLimit)
            {
                _spawnCooldown = 18;
                return;
            }

            double dm = _difficulty switch { DifficultyLevel.Easy=>0.65, DifficultyLevel.Hard=>1.15, DifficultyLevel.Jedi=>1.35, _=>0.9 };
            int levelPressure = Math.Min(_level, 7);
            _spawnCooldown = (int)(Math.Max(42, 96 - levelPressure * 5) / dm);

            if (_level % 5 == 0 && !_bossSpawned && _enemiesKilled >= _enemiesNeeded - 5) { SpawnBoss(); return; }

            EnemyType[] pool = _level < 3
                ? new[] { EnemyType.TieBasic }
                : _level < 6
                    ? new[] { EnemyType.TieBasic, EnemyType.TieInterceptor }
                    : new[] { EnemyType.TieBasic, EnemyType.TieInterceptor, EnemyType.TieBomber };

            var type  = pool[_rng.Next(pool.Length)];
            var enemy = new EnemyShip(type);
            enemy.X = 980;
            enemy.Y = _rng.NextDouble() * (680 - enemy.Height - 20) + 10;
            enemy.SpeedX *= (1 + (levelPressure - 1) * 0.045 * dm);
            enemy.FireRate = (int)(enemy.FireRate * Math.Min(1.45, 1.0 + _level * 0.035));
            enemy.Visual = DrawShip(ShipType.TieFighter, (int)enemy.Width, (int)enemy.Height, isEnemy: true);
            Canvas.SetLeft(enemy.Visual, enemy.X); Canvas.SetTop(enemy.Visual, enemy.Y);
            ObjectsCanvas.Children.Add(enemy.Visual);
            _enemies.Add(enemy);
        }

        void SpawnBoss()
        {
            _bossSpawned = true;
            var boss = new EnemyShip(EnemyType.StarDestroyer);
            boss.X = 1000; boss.Y = 680/2.0 - boss.Height/2;
            boss.Visual = DrawStarDestroyer((int)boss.Width, (int)boss.Height);
            Canvas.SetLeft(boss.Visual, boss.X); Canvas.SetTop(boss.Visual, boss.Y);
            ObjectsCanvas.Children.Add(boss.Visual);
            _enemies.Add(boss);
            ShowMsg(Lang.IsUA ? "⚠ ЗІРКОВИЙ РУЙНІВНИК!" : "⚠ STAR DESTROYER!", 2500);
        }

        void UpdateEnemies()
        {
            foreach (var en in _enemies.ToList())
            {
                if (!en.IsAlive) continue;
                en.X += en.SpeedX;
                if (en.WaveAmplitude > 0) { en.Tick++; en.Y += Math.Sin(en.Tick * en.WaveFreq) * 1.4; }
                en.UpdatePosition();
                if (en.X < -en.Width - 20) { en.IsAlive = false; Remove(en); continue; }
                if (--en.FireCooldown <= 0)
                {
                    en.FireCooldown = en.FireRate;
                    double sy = (_player.Y + _player.Height/2 - (en.Y + en.Height/2)) / 75.0;
                    SpawnBullet(en.X, en.Y + en.Height/2, -5.4, sy, false);
                }
            }
            _enemies.RemoveAll(e => !e.IsAlive);
        }

        void UpdatePowerUps()
        {
            foreach (var p in _powerUps.ToList())
            { p.X += p.Speed; p.UpdatePosition(); if (p.X < -40) { p.IsAlive = false; Remove(p); } }
            _powerUps.RemoveAll(p => !p.IsAlive);
        }

        void UpdateCoins()
        {
            foreach (var c in _coins.ToList())
            { c.X += c.Speed; c.UpdatePosition(); if (c.X < -30) { c.IsAlive = false; Remove(c); } }
            _coins.RemoveAll(c => !c.IsAlive);
        }

        void UpdateExplosions()
        {
            foreach (var ex in _explosions.ToList())
            {
                ex.Frame++;
                if (ex.Frame >= ex.MaxFrames) { ex.IsAlive = false; Remove(ex); continue; }
                if (ex.Visual is FrameworkElement fe)
                {
                    fe.Opacity = 1.0 - (double)ex.Frame / ex.MaxFrames;
                    if (ex.Visual.RenderTransform is ScaleTransform sc)
                    { double sv = 1.0 + (double)ex.Frame / ex.MaxFrames * 1.2; sc.ScaleX = sv; sc.ScaleY = sv; }
                }
            }
            _explosions.RemoveAll(e => !e.IsAlive);
        }

        void ScrollStars()
        {
            foreach (var star in _gameStars)
            {
                star.X -= star.Speed;
                if (star.X < -5) star.X = 965;
                Canvas.SetLeft(star.Visual, star.X);
            }
        }

        void CheckCollisions()
        {
            foreach (var b in _bullets.Where(b => b.IsPlayerBullet && b.IsAlive).ToList())
                foreach (var en in _enemies.Where(e => e.IsAlive).ToList())
                    if (b.CollidesWith(en))
                    {
                        en.HP -= b.Damage;
                        if (!_hasPiercing) { b.IsAlive = false; Remove(b); }
                        if (en.HP <= 0) KillEnemy(en); else FlashHit(en.Visual);
                        if (!_hasPiercing) break;
                    }

            foreach (var b in _bullets.Where(b => !b.IsPlayerBullet && b.IsAlive).ToList())
                if (b.CollidesWith(_player)) { b.IsAlive = false; Remove(b); HurtPlayer(12); }

            foreach (var en in _enemies.Where(e => e.IsAlive).ToList())
                if (en.CollidesWith(_player)) { en.IsAlive = false; Remove(en); HurtPlayer(25); MakeExplosion(en.X+en.Width/2, en.Y+en.Height/2, 60); }

            foreach (var p in _powerUps.Where(p => p.IsAlive).ToList())
                if (p.CollidesWith(_player)) { p.IsAlive = false; Remove(p); ApplyPowerUp(p.Type); }

            foreach (var c in _coins.Where(c => c.IsAlive).ToList())
                if (c.CollidesWith(_player))
                {
                    c.IsAlive = false; Remove(c);
                    int earned = (int)(c.Value * _coinMult);
                    _sessionCoins += earned; _totalCoins += earned;
                    FloatText($"+{earned}🪙", c.X, c.Y, Colors.Yellow);
                }
        }

        void KillEnemy(EnemyShip en)
        {
            en.IsAlive = false;
            _score += en.ScoreValue; _enemiesKilled++;
            MakeExplosion(en.X + en.Width/2, en.Y + en.Height/2, en.Type == EnemyType.StarDestroyer ? 110 : 50);
            Remove(en);
            for (int i = 0; i < Math.Max(1, en.CoinValue/5); i++)
                SpawnCoin(en.X + _rng.NextDouble()*en.Width, en.Y + _rng.NextDouble()*en.Height, 5);
            if (_rng.Next(100) < 20) SpawnPowerUp(en.X, en.Y);
            FloatText($"+{en.ScoreValue}", en.X, en.Y, Colors.Cyan);
        }

        void HurtPlayer(int dmg)
        {
            if (_player.IsInvincible) return;
            if (_player.ShieldHP > 0) { _player.ShieldHP = Math.Max(0, _player.ShieldHP - dmg); return; }
            _player.HP -= dmg;
            _player.IsInvincible = true; _player.InvincibleTimer = 90;
            BlinkPlayer();
            if (_player.HP <= 0) DoGameOver();
        }

        void ApplyPowerUp(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Health:      _player.HP = Math.Min(_player.MaxHP, _player.HP+35);  ShowMsg("❤ +35 HP!", 1200); break;
                case PowerUpType.Shield:      _player.ShieldHP = _player.MaxShieldHP;               ShowMsg(Lang.IsUA?"🛡 ЩИТ АКТИВОВАНО!":"🛡 SHIELD ACTIVATED!", 1200); break;
                case PowerUpType.Speed:       _player.SpeedMultiplier=1.9; _player.SpeedTimer=300;  ShowMsg(Lang.IsUA?"⚡ ПРИСКОРЕННЯ!":"⚡ SPEED BOOST!", 1200); break;
                case PowerUpType.DoubleLaser: _player.HasDoubleShot=true; _player.DoubleShotTimer=420; ShowMsg(Lang.IsUA?"💥 ПОДВІЙНИЙ ПОСТРІЛ!":"💥 DOUBLE SHOT!", 1200); break;
                case PowerUpType.ExtraLife:   _player.HP=_player.MaxHP;                             ShowMsg(Lang.IsUA?"💫 ПОВНЕ ВІДНОВЛЕННЯ!":"💫 FULL HEAL!", 1500); break;
            }
        }

        void AutoRepair() { if (_hasAutoRepair && _frameCount % 300 == 0 && _player.HP < _player.MaxHP) _player.HP++; }

        void MakeExplosion(double cx, double cy, double size)
        {
            var ex = new Explosion(cx, cy, size);
            var g  = new Grid { Width = size, Height = size };
            g.RenderTransformOrigin = new Point(0.5, 0.5);
            g.RenderTransform = new ScaleTransform(1, 1);
            foreach (var (r, op, col) in new[] {
                (size,     1.0, Colors.White),
                (size*0.8, 0.9, Colors.Yellow),
                (size*0.6, 0.8, Colors.Orange),
                (size*0.4, 0.7, Colors.OrangeRed) })
            {
                g.Children.Add(new Ellipse
                {
                    Width = r, Height = r,
                    Fill = new RadialGradientBrush(col, Colors.Transparent),
                    Opacity = op,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center,
                    Effect = new DropShadowEffect { Color = col, BlurRadius = 14, ShadowDepth = 0 }
                });
            }
            ex.Visual = g;
            Canvas.SetLeft(g, ex.X); Canvas.SetTop(g, ex.Y);
            ObjectsCanvas.Children.Add(g);
            _explosions.Add(ex);
        }

        void SpawnCoin(double x, double y, int val)
        {
            var c  = new Coin(x, y, val);
            var el = new Ellipse
            {
                Width = 20, Height = 20,
                Fill = new RadialGradientBrush(Colors.Yellow, Colors.Goldenrod),
                Stroke = Brushes.Gold, StrokeThickness = 1.5,
                Effect = new DropShadowEffect { Color = Colors.Yellow, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.6 }
            };
            c.Visual = el;
            Canvas.SetLeft(el, x); Canvas.SetTop(el, y);
            ObjectsCanvas.Children.Add(el);
            _coins.Add(c);
        }

        void SpawnPowerUp(double x, double y)
        {
            var types = Enum.GetValues<PowerUpType>();
            var type  = types[_rng.Next(types.Length)];
            var pu    = new PowerUp(type, x, y);
            string emoji = type switch { PowerUpType.Health=>"❤", PowerUpType.Shield=>"🛡", PowerUpType.Speed=>"⚡", PowerUpType.DoubleLaser=>"💥", _=>"💫" };
            Color  col   = type switch { PowerUpType.Health=>Colors.Red, PowerUpType.Shield=>Colors.Cyan, PowerUpType.Speed=>Colors.Yellow, PowerUpType.DoubleLaser=>Colors.Orange, _=>Colors.White };
            var border = new Border
            {
                Width=32, Height=32,
                Background = new SolidColorBrush(Color.FromArgb(180,0,0,0)),
                BorderBrush = new SolidColorBrush(col), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6),
                Child = new TextBlock { Text=emoji, FontSize=18, TextAlignment=TextAlignment.Center, VerticalAlignment=VerticalAlignment.Center },
                Effect = new DropShadowEffect { Color=col, BlurRadius=14, ShadowDepth=0, Opacity=0.8 }
            };
            pu.Visual = border;
            Canvas.SetLeft(border, x); Canvas.SetTop(border, y);
            ObjectsCanvas.Children.Add(border);
            _powerUps.Add(pu);
        }

        void UpdateHUD()
        {
            ScoreText.Text    = $"{Lang.ScoreHUD}: {_score:D6}";
            CoinsText.Text    = $"🪙 {_sessionCoins}";
            LevelText.Text    = $"{Lang.LevelHUD}: {_level}";
            HPBar.Value       = _player.HP;
            HPBar.Maximum     = _player.MaxHP;
            ShieldBar.Value   = _player.ShieldHP;
            ShieldBar.Maximum = _player.MaxShieldHP;
        }

        void CheckLevelUp()
        {
            if (_enemiesKilled >= _enemiesNeeded + (_level-1)*5)
            {
                _level++; _enemiesNeeded += 5; _bossSpawned = false;
                ShowMsg($"🌟 {Lang.LevelHUD} {_level}!", 2000);
                if (_level > 10) DoVictory();
            }
        }




        void DoGameOver()
        {
            _gameTimer?.Stop(); _fpsTimer?.Stop();
            ClearInput();
            _state = GameState.GameOver;
            _db.SaveScore(_score, _level, _selectedShip.Name, _sessionCoins);
            SaveCoins();
            FinalScoreText.Text = $"{Lang.FinalScore}: {_score:D6}";
            FinalCoinsText.Text = $"{Lang.FinalCoins}: {_totalCoins}  (+{_sessionCoins})";
            GameOverScreen.Visibility = Visibility.Visible;
        }

        void DoVictory()
        {
            _gameTimer?.Stop(); _fpsTimer?.Stop();
            ClearInput();
            _state = GameState.Victory;
            _db.SaveScore(_score, _level, _selectedShip.Name, _sessionCoins);
            SaveCoins();
            VictoryScoreText.Text = $"{Lang.FinalScore}: {_score:D6}\n{Lang.FinalCoins}: +{_sessionCoins}";
            VictoryScreen.Visibility = Visibility.Visible;
        }

        void Resume_Click(object s, RoutedEventArgs e)           { ClearInput(); PauseScreen.Visibility=Visibility.Collapsed; _state=GameState.Playing; _gameTimer?.Start(); GameCanvas.Focus(); }
        void RestartFromPause_Click(object s, RoutedEventArgs e) { ClearInput(); PauseScreen.Visibility=Visibility.Collapsed; ObjectsCanvas.Children.Clear(); StartGame(); }
        void MenuFromPause_Click(object s, RoutedEventArgs e)    { ClearInput(); _gameTimer?.Stop(); PauseScreen.Visibility=Visibility.Collapsed; ObjectsCanvas.Children.Clear(); ShowMainMenu(); }
        void RestartGame_Click(object s, RoutedEventArgs e)      { ClearInput(); GameOverScreen.Visibility=Visibility.Collapsed; ObjectsCanvas.Children.Clear(); StartGame(); }
        void MenuFromGameOver_Click(object s, RoutedEventArgs e) { ClearInput(); GameOverScreen.Visibility=Visibility.Collapsed; VictoryScreen.Visibility=Visibility.Collapsed; ObjectsCanvas.Children.Clear(); ShowMainMenu(); }
        void NextLevel_Click(object s, RoutedEventArgs e)        { ClearInput(); VictoryScreen.Visibility=Visibility.Collapsed; _level=1; ObjectsCanvas.Children.Clear(); StartGame(); }




        void Remove(GameObject obj) { if (obj.Visual != null) ObjectsCanvas.Children.Remove(obj.Visual); }

        void FlashHit(UIElement el)
        {
            if (el == null) return;
            el.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, new Duration(TimeSpan.FromMilliseconds(120))));
        }

        void BlinkPlayer()
        {
            if (_player.Visual == null) return;
            var anim = new DoubleAnimationUsingKeyFrames();
            for (int i = 0; i < 6; i++)
                anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(i%2==0 ? 0.15 : 1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(i*100))));
            anim.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(600))));
            _player.Visual.BeginAnimation(OpacityProperty, anim);
        }

        void FloatText(string text, double x, double y, Color color)
        {
            var tb = new TextBlock
            {
                Text = text, Foreground = new SolidColorBrush(color),
                FontFamily = new FontFamily("Courier New"), FontSize = 15, FontWeight = FontWeights.Bold,
                Effect = new DropShadowEffect { Color = color, BlurRadius = 8, ShadowDepth = 0 }
            };
            Canvas.SetLeft(tb, x); Canvas.SetTop(tb, y);
            ObjectsCanvas.Children.Add(tb);
            var fade = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromSeconds(1)));
            var move = new DoubleAnimation(y, y-44,  new Duration(TimeSpan.FromSeconds(1)));
            fade.Completed += (_, _) => ObjectsCanvas.Children.Remove(tb);
            tb.BeginAnimation(OpacityProperty, fade);
            tb.BeginAnimation(Canvas.TopProperty, move);
        }

        void ShowMsg(string text, int ms)
        {
            GameMessage.Text = text;
            GameMessage.Visibility = Visibility.Visible;
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (_, _) => { t.Stop(); GameMessage.Visibility = Visibility.Collapsed; };
            t.Start();
        }




        void BuildStarField(Canvas canvas, int count, bool animate = false)
        {
            canvas.Children.Clear();
            var rng = new Random();
            for (int i = 0; i < count; i++)
            {
                double sz    = rng.NextDouble() * 2.8 + 0.4;
                byte   alpha = (byte)rng.Next(80, 220);
                var el = new Ellipse
                {
                    Width = sz, Height = sz,
                    Fill = new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 255))
                };
                Canvas.SetLeft(el, rng.NextDouble() * 960);
                Canvas.SetTop(el,  rng.NextDouble() * 680);
                canvas.Children.Add(el);

                if (animate && rng.Next(100) < 30)
                {
                    var twinkle = new DoubleAnimation(0.2, 1.0, new Duration(TimeSpan.FromSeconds(rng.NextDouble() * 2 + 1)))
                    {
                        AutoReverse = true,
                        RepeatBehavior = RepeatBehavior.Forever,
                        BeginTime = TimeSpan.FromSeconds(rng.NextDouble() * 3)
                    };
                    el.BeginAnimation(OpacityProperty, twinkle);
                }
            }
        }




        UIElement DrawShip(ShipType type, int w, int h, bool isEnemy = false)
        {
            var cv = new Canvas { Width = w, Height = h };
            switch (type)
            {
                case ShipType.XWing:  DrawXWing(cv, w, h);  break;
                case ShipType.AWing:  DrawAWing(cv, w, h);  break;
                case ShipType.YWing:  DrawYWing(cv, w, h);  break;
                case ShipType.Falcon: DrawFalcon(cv, w, h); break;
                default:              DrawTIE(cv, w, h, isEnemy); break;
            }
            return cv;
        }

        void DrawXWing(Canvas cv, int w, int h)
        {
            Image img = new Image();
            img.Width = w;
            img.Height = h;
            img.Source = new BitmapImage(
                new Uri("pack://application:,,,/images/x-wing.png", UriKind.Absolute)
            );
            cv.Children.Add(img);
        }

        void DrawAWing(Canvas cv, int w, int h)
        {
            DrawShipImage(cv, w, h, "pack://application:,,,/images/A-Wing.png", 1.55);
        }

        void DrawYWing(Canvas cv, int w, int h)
        {
            DrawShipImage(cv, w, h, "pack://application:,,,/images/Y-Wing.png", 1.55);
        }

        void DrawFalcon(Canvas cv, int w, int h)
        {
            Image img = new Image();
            img.Width = w;
            img.Height = h;
            img.Source = new BitmapImage(
                new Uri("pack://application:,,,/images/falcon.png", UriKind.Absolute)
            );
            cv.Children.Add(img);
        }

        void DrawTIE(Canvas cv, int w, int h, bool isEnemy)
        {
            DrawShipImage(cv, w, h, "pack://application:,,,/images/Tie-Fighter.png", 1.45);
        }

        void DrawShipImage(Canvas cv, int w, int h, string uri, double scale)
        {
            cv.ClipToBounds = true;
            Image img = new Image
            {
                Width = w * scale,
                Height = h * scale,
                Stretch = Stretch.Uniform,
                Source = new BitmapImage(new Uri(uri, UriKind.Absolute))
            };
            Canvas.SetLeft(img, -(img.Width - w) / 2.0);
            Canvas.SetTop(img, -(img.Height - h) / 2.0);
            cv.Children.Add(img);
        }

        UIElement DrawStarDestroyer(int w, int h)
        {
            var cv = new Canvas { Width = w, Height = h };
            cv.Children.Add(Poly(new[]{new P(w*.98,h*.5),new P(0,h*.05),new P(0,h*.95)},
                Color.FromRgb(100,100,115), Color.FromRgb(140,140,155)));
            cv.Children.Add(Poly(new[]{new P(w*.7,h*.5),new P(w*.3,h*.35),new P(w*.3,h*.65)},
                Color.FromRgb(130,130,145), Color.FromRgb(160,160,175)));
            for (int i = 0; i < 6; i++)
                cv.Children.Add(Rect(w*(0.08+i*0.08), h*.3, w*.05, h*.4, Color.FromRgb(80,80,90)));
            for (int i = 0; i < 3; i++)
                cv.Children.Add(Ellp(w*.06, h*.18, 0, h*(.2+i*0.22), Color.FromRgb(100,160,255), Color.FromRgb(150,200,255)));
            return cv;
        }


        struct P { public double X, Y; public P(double x, double y) { X=x; Y=y; } }

        Polygon Poly(P[] pts, Color fill, Color stroke = default, double strokeW = 1)
        {
            var p = new Polygon { Fill = new SolidColorBrush(fill), StrokeThickness = strokeW };
            if (stroke != default) p.Stroke = new SolidColorBrush(stroke);
            foreach (var pt in pts) p.Points.Add(new Point(pt.X, pt.Y));
            return p;
        }

        Ellipse Ellp(double ww, double hh, double left, double top, Color fill, Color glowColor = default)
        {
            var e = new Ellipse { Width = ww, Height = hh, Fill = new SolidColorBrush(fill) };
            if (glowColor != default) e.Effect = new DropShadowEffect { Color = glowColor, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.7 };
            Canvas.SetLeft(e, left); Canvas.SetTop(e, top);
            return e;
        }

        Rectangle Rect(double left, double top, double ww, double hh, Color fill, Color glow = default, double radius = 0)
        {
            var r = new Rectangle { Width = ww, Height = hh, Fill = new SolidColorBrush(fill), RadiusX = radius, RadiusY = radius };
            if (glow != default) r.Effect = new DropShadowEffect { Color = glow, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.6 };
            Canvas.SetLeft(r, left); Canvas.SetTop(r, top);
            return r;
        }

        System.Windows.Shapes.Line Line(double x1, double y1, double x2, double y2, Color color)
            => new System.Windows.Shapes.Line
            {
                X1=x1, Y1=y1, X2=x2, Y2=y2,
                Stroke = new SolidColorBrush(color), StrokeThickness = 0.8, Opacity = 0.5
            };




        void GameCanvas_KeyDown(object s, KeyEventArgs e)
        {
            _keys.Add(e.Key);
            if (e.Key == Key.P && _state == GameState.Playing)
            { ClearInput(); _gameTimer?.Stop(); _state = GameState.Paused; PauseScreen.Visibility = Visibility.Visible; e.Handled = true; }
        }
        void GameCanvas_KeyUp(object s, KeyEventArgs e) => _keys.Remove(e.Key);
        void Window_KeyDown(object s, KeyEventArgs e)
        {
            if (e.Handled) return;
            if (_state == GameState.Playing) GameCanvas_KeyDown(s, e);
            if (e.Key == Key.Escape && _state == GameState.Playing)
            { ClearInput(); _gameTimer?.Stop(); _state = GameState.Paused; PauseScreen.Visibility = Visibility.Visible; e.Handled = true; }
        }

        void ClearInput() => _keys.Clear();
    }
}
