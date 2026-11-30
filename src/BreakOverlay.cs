using System;
using System.Collections.Generic;
using Stream = System.IO.Stream;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WinForms = System.Windows.Forms;

namespace EyePet
{
    public sealed class BreakOverlay
    {
        private readonly AppConfig cfg;
        private readonly List<BreakWindow> windows = new List<BreakWindow>();

        public event Action SkipRequested;

        public BreakOverlay(AppConfig config)
        {
            cfg = config;
        }

        public bool IsOpen { get; private set; }

        public void Show(int restSeconds)
        {
            Hide();

            double scale = 1.0;
            try
            {
                WinForms.Screen primary = WinForms.Screen.PrimaryScreen;
                if (primary != null && primary.Bounds.Width > 0)
                    scale = SystemParameters.PrimaryScreenWidth / primary.Bounds.Width;
            }
            catch { }

            foreach (WinForms.Screen sc in WinForms.Screen.AllScreens)
            {
                BreakWindow w = new BreakWindow(cfg.AllowSkip, cfg.Strict);
                w.SkipClicked += delegate { if (SkipRequested != null) SkipRequested(); };
                w.Left = sc.Bounds.Left * scale;
                w.Top = sc.Bounds.Top * scale;
                w.Width = sc.Bounds.Width * scale;
                w.Height = sc.Bounds.Height * scale;
                w.UpdateUi(restSeconds, 1.0);
                w.Show();
                windows.Add(w);
            }

            IsOpen = true;
            if (windows.Count > 0)
            {
                windows[0].Activate();
            }
        }

        public void Update(int remaining, double progress)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                windows[i].UpdateUi(remaining, progress);
            }
        }

        public void Hide()
        {
            for (int i = 0; i < windows.Count; i++)
            {
                windows[i].CloseNow();
            }
            windows.Clear();
            IsOpen = false;
        }
    }

    internal sealed class BreakWindow : Window
    {
        private static readonly BitmapSource BackgroundArt = LoadBackgroundArt();
        private const string RestPrompt = "一个人若只看到情和杀，他只是棋子；若能看到“局”，他便已是棋手了！  ";
        private readonly Path arc;
        private readonly TextBlock count;
        private readonly TextBlock sub;
        private readonly Grid root;
        private readonly bool allowSkip;
        private readonly bool strict;
        private bool allowClose;

        public event Action SkipClicked;

        public BreakWindow(bool allowSkip, bool strict)
        {
            this.allowSkip = allowSkip;
            this.strict = strict;

            Title = AppInfo.Name;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Background = Ui.B(Color.FromRgb(20, 16, 12));

            root = new Grid();
            root.ClipToBounds = true;
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            ColumnDefinition controls = new ColumnDefinition { Width = new GridLength(0.44, GridUnitType.Star) };
            root.ColumnDefinitions.Add(controls);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.56, GridUnitType.Star) });

            Image art = new Image
            {
                Source = BackgroundArt,
                Stretch = Stretch.Fill,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            AddBackdrop(art);
            LinearGradientBrush shade = new LinearGradientBrush(
                Color.FromArgb(205, 20, 14, 10), Colors.Transparent, 0);
            shade.GradientStops[1].Color = Color.FromArgb(0, 20, 14, 10);
            shade.GradientStops[1].Offset = 0.67;
            AddBackdrop(new Border { Background = shade, IsHitTestVisible = false });
            root.SizeChanged += delegate
            {
                double width = root.ActualWidth;
                double height = root.ActualHeight;
                // Fill common widescreen displays while limiting distortion on extreme ratios.
                art.Width = Math.Min(width, height * 16 / 9);
                art.Height = Math.Min(height, width * 10 / 16);
                controls.Width = new GridLength(width / Math.Max(1, height) < 1.2 ? 1 : 0.44, GridUnitType.Star);
                root.ColumnDefinitions[1].Width = new GridLength(1 - controls.Width.Value, GridUnitType.Star);
            };

            StackPanel col = new StackPanel();
            col.HorizontalAlignment = HorizontalAlignment.Center;
            col.VerticalAlignment = VerticalAlignment.Center;

            Grid ring = new Grid();
            ring.Width = 300;
            ring.Height = 300;

            Ellipse track = new Ellipse();
            track.Width = 252;
            track.Height = 252;
            track.Stroke = new SolidColorBrush(Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF));
            track.StrokeThickness = 14;
            ring.Children.Add(track);

            arc = new Path();
            arc.Stroke = Ui.B(Color.FromRgb(232, 190, 107));
            arc.StrokeThickness = 14;
            arc.StrokeStartLineCap = PenLineCap.Round;
            arc.StrokeEndLineCap = PenLineCap.Round;
            ring.Children.Add(arc);

            StackPanel numberPanel = new StackPanel();
            numberPanel.HorizontalAlignment = HorizontalAlignment.Center;
            numberPanel.VerticalAlignment = VerticalAlignment.Center;

            count = Ui.T("20", 86, Colors.White, FontWeights.SemiBold);
            count.HorizontalAlignment = HorizontalAlignment.Center;
            count.TextAlignment = TextAlignment.Center;
            count.FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI");
            count.LineHeight = 94;
            numberPanel.Children.Add(count);

            TextBlock unit = Ui.T("秒", 12, Color.FromArgb(0x88, 0xFF, 0xFF, 0xFF), FontWeights.Normal);
            unit.HorizontalAlignment = HorizontalAlignment.Center;
            unit.Margin = new Thickness(0, -8, 0, 0);
            numberPanel.Children.Add(unit);

            ring.Children.Add(numberPanel);
            col.Children.Add(ring);

            TextBlock title = Ui.T("闭心之术", 30, Colors.White, FontWeights.SemiBold);
            title.HorizontalAlignment = HorizontalAlignment.Center;
            title.Margin = new Thickness(0, 14, 0, 0);
            col.Children.Add(title);

            sub = Ui.T(RestPrompt, 15, Colors.White, FontWeights.Normal);
            sub.HorizontalAlignment = HorizontalAlignment.Center;
            sub.TextAlignment = TextAlignment.Center;
            sub.TextWrapping = TextWrapping.Wrap;
            sub.MaxWidth = 320;
            sub.MinHeight = 48;
            sub.Margin = new Thickness(0, 10, 0, 0);
            col.Children.Add(sub);

            Viewbox countdown = new Viewbox { Child = col, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(12) };
            Grid.SetRow(countdown, 1);
            root.Children.Add(countdown);

            if (allowSkip)
            {
                Border skip = Ui.Pill("跳过这次休息 · Esc", delegate { RaiseSkip(); });
                skip.HorizontalAlignment = HorizontalAlignment.Center;
                skip.VerticalAlignment = VerticalAlignment.Bottom;
                skip.Margin = new Thickness(0, 0, 0, 46);
                Grid.SetRow(skip, 2);
                root.Children.Add(skip);
            }
            else
            {
                TextBlock locked = Ui.T("倒计时结束后自动返回", 12, Colors.White, FontWeights.Normal);
                locked.HorizontalAlignment = HorizontalAlignment.Center;
                locked.Margin = new Thickness(0, 0, 0, 52);
                Grid.SetRow(locked, 2);
                root.Children.Add(locked);
            }

            Content = root;

            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e)
            {
                if (!allowClose) e.Cancel = true;
            };

            Deactivated += delegate
            {
                if (!strict || !IsVisible) return;
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (!IsVisible || allowClose) return;
                    Topmost = true;
                    Activate();
                }), System.Windows.Threading.DispatcherPriority.Background);
            };

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape && allowSkip)
                {
                    RaiseSkip();
                    e.Handled = true;
                }
            };
        }

        public FrameworkElement Root { get { return root; } }

        private void AddBackdrop(FrameworkElement element)
        {
            Grid.SetRowSpan(element, root.RowDefinitions.Count);
            Grid.SetColumnSpan(element, root.ColumnDefinitions.Count);
            root.Children.Add(element);
        }

        private static BitmapSource LoadBackgroundArt()
        {
            using (Stream stream = typeof(BreakWindow).Assembly.GetManifestResourceStream("EyePet.Rest.jpg"))
            {
                BitmapFrame art = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                art.Freeze();
                return art;
            }
        }

        private void RaiseSkip()
        {
            if (!allowSkip) return;
            if (SkipClicked != null) SkipClicked();
        }

        public void UpdateUi(int remaining, double progress)
        {
            count.Text = remaining.ToString();
            SetArc(progress);
            if (remaining <= 5)
                sub.Text = "模糊了我双眼的，是雨？还是血？";
            else
                sub.Text = RestPrompt;
        }

        private void SetArc(double progress)
        {
            if (progress <= 0.001 || progress > 1.0)
            {
                arc.Data = null;
                return;
            }

            double cx = 150;
            double cy = 150;
            double r = 126;
            double a0 = -Math.PI / 2.0;
            double a1 = a0 + progress * Math.PI * 2.0;

            Point start = new Point(cx + r * Math.Cos(a0), cy + r * Math.Sin(a0));
            Point end = new Point(cx + r * Math.Cos(a1), cy + r * Math.Sin(a1));

            PathFigure fig = new PathFigure();
            fig.StartPoint = start;
            fig.IsClosed = false;
            fig.IsFilled = false;
            fig.Segments.Add(new ArcSegment(end, new Size(r, r), 0, progress > 0.5, SweepDirection.Clockwise, true));

            PathGeometry geo = new PathGeometry();
            geo.Figures.Add(fig);
            arc.Data = geo;
        }

        public void CloseNow()
        {
            allowClose = true;
            try { Close(); }
            catch { }
        }
    }
}
