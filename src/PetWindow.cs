using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace EyePet
{
    public sealed class PetWindow : Window
    {
        private readonly AppConfig cfg;
        private readonly PetArtView art;
        private readonly PetSprites sprites;
        private readonly SpritePlayer player;
        private readonly Image petImage;
        private readonly TranslateTransform imageHop = new TranslateTransform(0, 0);
        private readonly SpeechBubble bubble;
        private readonly DispatcherTimer blinkTimer;
        private readonly Random rnd = new Random();
        private readonly ContextMenu menu;
        private readonly MenuItem pauseItem;
        private readonly double aspect;
        private bool dragging;
        private bool statusShown;
        private Point dragStart;
        private double startLeft;
        private double startTop;

        public event Action BreakNowRequested;
        public event Action PauseRequested;
        public event Action SettingsRequested;
        public event Action HideRequested;
        public event Action ExitRequested;

        public string StatusText { get; set; }
        public bool IsPaused { get; set; }

        public string Mode { get { return sprites != null ? "image" : "vector"; } }

        public PetWindow(AppConfig config)
        {
            cfg = config;
            Title = AppInfo.Name;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;

            sprites = PetSprites.Load();
            aspect = 170.0 / 190.0;

            if (sprites != null)
            {
                double ratio = sprites.Idle.Aspect;
                if (ratio > 0.1 && ratio < 10.0) aspect = ratio;

                petImage = new Image();
                petImage.Stretch = Stretch.Uniform;
                petImage.Source = sprites.Idle.Frames[0];
                petImage.RenderTransform = imageHop;
                Content = petImage;

                player = new SpritePlayer(petImage);
                player.Play(sprites.Idle);
                IsVisibleChanged += delegate { player.SetVisible(IsVisible); };
            }
            else
            {
                art = PetArtView.Create();
                Viewbox view = new Viewbox();
                view.Stretch = Stretch.Fill;
                view.Child = art.Root;
                Content = view;
                art.StartAnimations();
            }

            Height = 190 * cfg.PetScale;
            Width = Height * aspect;
            StatusText = "";

            if (cfg.HasPos)
            {
                Left = cfg.PosX;
                Top = cfg.PosY;
            }
            else
            {
                Rect wa = SystemParameters.WorkArea;
                Left = wa.Right - Width - 28;
                Top = wa.Bottom - Height - 6;
            }

            menu = BuildMenu(out pauseItem);
            SourceInitialized += OnSourceInitialized;

            MouseLeftButtonDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseLeftButtonUp += OnMouseUp;
            MouseRightButtonUp += OnMouseRightUp;
            MouseEnter += OnMouseEnter;
            MouseLeave += OnMouseLeave;

            bubble = new SpeechBubble();
            blinkTimer = new DispatcherTimer();
            blinkTimer.Tick += OnBlink;
            if (sprites == null) ScheduleBlink();
            Closed += delegate
            {
                blinkTimer.Stop();
                if (player != null) player.SetVisible(false);
            };
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            Native.SetPetWindowStyles(new WindowInteropHelper(this).Handle);
            ClampToScreen();
        }

        private ContextMenu BuildMenu(out MenuItem pause)
        {
            ContextMenu cm = new ContextMenu();
            cm.FontFamily = Ui.Font;
            cm.FontSize = 13;
            cm.Padding = new Thickness(6);
            cm.HasDropShadow = true;

            MenuItem brk = new MenuItem();
            brk.Header = "现在休息一下";
            brk.Click += delegate { Fire(BreakNowRequested); };
            cm.Items.Add(brk);

            pause = new MenuItem();
            pause.Header = "暂停计时";
            pause.Click += delegate { Fire(PauseRequested); };
            cm.Items.Add(pause);

            cm.Items.Add(new Separator());

            MenuItem settings = new MenuItem();
            settings.Header = "设置…";
            settings.Click += delegate { Fire(SettingsRequested); };
            cm.Items.Add(settings);

            MenuItem hide = new MenuItem();
            hide.Header = "隐藏桌宠";
            hide.Click += delegate { Fire(HideRequested); };
            cm.Items.Add(hide);

            cm.Items.Add(new Separator());

            MenuItem exit = new MenuItem();
            exit.Header = "退出" + AppInfo.Name;
            exit.Click += delegate { Fire(ExitRequested); };
            cm.Items.Add(exit);

            cm.Opened += delegate { pauseItem.Header = IsPaused ? "继续计时" : "暂停计时"; };
            return cm;
        }

        private static void Fire(Action a)
        {
            if (a != null) a();
        }

        private void OnMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.ClickCount == 2)
            {
                HopOnce();
                Say("因为她有一双鬼魅般的眼睛……就像你的。", 4);
                e.Handled = true;
                return;
            }
            dragging = true;
            dragStart = PointToScreen(e.GetPosition(this));
            startLeft = Left;
            startTop = Top;
            CaptureMouse();
            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Point p = PointToScreen(e.GetPosition(this));
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            Left = startLeft + (p.X - dragStart.X) / dpi.DpiScaleX;
            Top = startTop + (p.Y - dragStart.Y) / dpi.DpiScaleY;
            bubble.Reposition();
        }

        private void OnMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            ReleaseMouseCapture();
            ClampToScreen();
            cfg.PosX = Left;
            cfg.PosY = Top;
            cfg.HasPos = true;
            cfg.Save();
            e.Handled = true;
        }

        private void OnMouseRightUp(object sender, MouseButtonEventArgs e)
        {
            menu.PlacementTarget = this;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private void OnMouseEnter(object sender, MouseEventArgs e)
        {
            statusShown = true;
            bubble.ShowText(StatusText, this, 600);
        }

        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            statusShown = false;
            bubble.HideNow();
        }

        private void OnBlink(object sender, EventArgs e)
        {
            blinkTimer.Stop();
            if (!IsPaused && sprites == null)
            {
                art.Blink();
            }
            ScheduleBlink();
        }

        private void ScheduleBlink()
        {
            blinkTimer.Interval = TimeSpan.FromSeconds(2.4 + rnd.NextDouble() * 3.6);
            blinkTimer.Start();
        }

        public void Say(string text, int seconds)
        {
            statusShown = false;
            bubble.ShowText(text, this, seconds);
        }

        public void TickStatus(string text)
        {
            StatusText = text;
            if (!IsMouseOver) return;
            if (!statusShown) return;
            bubble.UpdateText(text);
        }

        public void HopOnce()
        {
            if (sprites != null)
            {
                PetArtView.HopTransform(imageHop);
            }
            else
            {
                art.HopOnce();
            }
        }

        public void SetResting(bool resting)
        {
            if (sprites != null)
            {
                player.Play(resting ? sprites.Rest : sprites.Idle);
            }
            else
            {
                art.SetHappy(resting);
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            pauseItem.Header = paused ? "继续计时" : "暂停计时";
        }

        public void ApplyScale(double scale)
        {
            double cx = Left + Width / 2.0;
            double cy = Top + Height / 2.0;
            Height = 190 * scale;
            Width = Height * aspect;
            Left = cx - Width / 2.0;
            Top = cy - Height / 2.0;
            ClampToScreen();
        }

        public bool IsMenuOpen { get { return menu.IsOpen; } }

        public bool OpenMenuForTest()
        {
            menu.PlacementTarget = this;
            menu.Placement = PlacementMode.MousePoint;
            menu.IsOpen = true;
            return menu.IsOpen;
        }

        public void CloseMenuForTest()
        {
            menu.IsOpen = false;
        }

        public void ClampToScreen()
        {
            double vl = SystemParameters.VirtualScreenLeft;
            double vt = SystemParameters.VirtualScreenTop;
            double vr = vl + SystemParameters.VirtualScreenWidth;
            double vb = vt + SystemParameters.VirtualScreenHeight;

            double minLeft = vl - Width + 44;
            double maxLeft = vr - 44;
            double minTop = vt - Height + 44;
            double maxTop = vb - 44;

            if (Left < minLeft) Left = minLeft;
            if (Left > maxLeft) Left = maxLeft;
            if (Top < minTop) Top = minTop;
            if (Top > maxTop) Top = maxTop;
        }
    }
}
