using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EyePet
{
    public sealed class SettingsWindow : Window
    {
        private readonly AppConfig cfg;
        private Slider workSlider;
        private Slider restSlider;
        private Slider scaleSlider;
        private TextBlock workValue;
        private TextBlock restValue;
        private TextBlock scaleValue;
        private CheckBox soundBox;
        private CheckBox skipBox;
        private CheckBox strictBox;
        private CheckBox autoBox;

        public bool Saved { get; private set; }

        public SettingsWindow(AppConfig config, string trayStatus = null)
        {
            cfg = config;

            Title = AppInfo.Name + "设置";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            Width = 470;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ShowInTaskbar = false;
            FontFamily = Ui.Font;

            Border card = Ui.Card(BuildBody(trayStatus), 18);
            card.Margin = new Thickness(18);
            Content = card;
        }

        private FrameworkElement BuildBody(string trayStatus)
        {
            StackPanel root = new StackPanel();

            Grid header = new Grid();
            header.Height = 52;
            header.Background = Brushes.Transparent;
            header.MouseLeftButtonDown += delegate { try { DragMove(); } catch { } };

            TextBlock title = Ui.T(Title, 15, Ui.Ink, FontWeights.SemiBold);
            title.VerticalAlignment = VerticalAlignment.Center;
            title.Margin = new Thickness(22, 0, 0, 0);
            header.Children.Add(title);

            Border close = new Border();
            close.Width = 34;
            close.Height = 34;
            close.CornerRadius = new CornerRadius(17);
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.VerticalAlignment = VerticalAlignment.Center;
            close.Margin = new Thickness(0, 0, 14, 0);
            close.Cursor = Cursors.Hand;
            TextBlock x = Ui.T("×", 18, Ui.InkSoft, FontWeights.Normal);
            x.HorizontalAlignment = HorizontalAlignment.Center;
            x.VerticalAlignment = VerticalAlignment.Center;
            close.Child = x;
            close.MouseEnter += delegate { close.Background = Ui.A(Ui.Ink, 0x11); };
            close.MouseLeave += delegate { close.Background = Brushes.Transparent; };
            close.MouseLeftButtonUp += delegate { Close(); };
            header.Children.Add(close);

            root.Children.Add(header);

            StackPanel body = new StackPanel();
            body.Margin = new Thickness(22, 0, 22, 0);

            body.Children.Add(Section("节奏"));
            body.Children.Add(Row("工作时长", WorkRow()));
            body.Children.Add(Row("休息时长", RestRow()));
            body.Children.Add(Hint("20 分钟工作 + 20 秒远眺，是最经典的 20-20-20 护眼节奏。"));

            body.Children.Add(Section("行为"));
            soundBox = Box("到点播放提示音", cfg.Sound);
            skipBox = Box("允许跳过休息（Esc）", cfg.AllowSkip);
            strictBox = Box("休息时保持置顶并抢回焦点", cfg.Strict);
            autoBox = Box("开机自动启动", cfg.AutoStart);
            body.Children.Add(soundBox);
            body.Children.Add(skipBox);
            body.Children.Add(strictBox);
            body.Children.Add(autoBox);
            if (trayStatus != null) body.Children.Add(Hint(trayStatus));

            body.Children.Add(Section("外观"));
            body.Children.Add(Row("桌宠大小", ScaleRow()));

            root.Children.Add(body);

            Grid footer = new Grid();
            footer.Margin = new Thickness(22, 20, 22, 20);

            Button reset = Ui.Btn("恢复默认", false);
            reset.HorizontalAlignment = HorizontalAlignment.Left;
            reset.Click += delegate { RestoreDefaults(); };
            footer.Children.Add(reset);

            StackPanel right = new StackPanel();
            right.Orientation = Orientation.Horizontal;
            right.HorizontalAlignment = HorizontalAlignment.Right;

            Button cancel = Ui.Btn("取消", false);
            cancel.Margin = new Thickness(0, 0, 10, 0);
            cancel.Click += delegate { Close(); };
            right.Children.Add(cancel);

            Button save = Ui.Btn("保存", true);
            save.Click += delegate { Apply(); };
            right.Children.Add(save);

            footer.Children.Add(right);
            root.Children.Add(footer);

            return root;
        }

        private FrameworkElement WorkRow()
        {
            workSlider = new Slider();
            workSlider.Minimum = 5;
            workSlider.Maximum = 60;
            workSlider.TickFrequency = 5;
            workSlider.IsSnapToTickEnabled = true;
            workSlider.Value = cfg.WorkMinutes;
            workSlider.Width = 200;
            workSlider.VerticalAlignment = VerticalAlignment.Center;
            workSlider.IsMoveToPointEnabled = true;

            workValue = Ui.T("", 13, Ui.InkSoft, FontWeights.Normal);
            workValue.Width = 64;
            workValue.Margin = new Thickness(12, 0, 0, 0);
            workValue.VerticalAlignment = VerticalAlignment.Center;

            workSlider.ValueChanged += delegate
            {
                workValue.Text = ((int)workSlider.Value) + " 分钟";
            };
            workValue.Text = ((int)workSlider.Value) + " 分钟";

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.Children.Add(workSlider);
            sp.Children.Add(workValue);
            return sp;
        }

        private FrameworkElement RestRow()
        {
            restSlider = new Slider();
            restSlider.Minimum = 5;
            restSlider.Maximum = 120;
            restSlider.TickFrequency = 5;
            restSlider.IsSnapToTickEnabled = true;
            restSlider.Value = cfg.RestSeconds;
            restSlider.Width = 200;
            restSlider.VerticalAlignment = VerticalAlignment.Center;
            restSlider.IsMoveToPointEnabled = true;

            restValue = Ui.T("", 13, Ui.InkSoft, FontWeights.Normal);
            restValue.Width = 64;
            restValue.Margin = new Thickness(12, 0, 0, 0);
            restValue.VerticalAlignment = VerticalAlignment.Center;

            restSlider.ValueChanged += delegate
            {
                restValue.Text = ((int)restSlider.Value) + " 秒";
            };
            restValue.Text = ((int)restSlider.Value) + " 秒";

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.Children.Add(restSlider);
            sp.Children.Add(restValue);
            return sp;
        }

        private FrameworkElement ScaleRow()
        {
            scaleSlider = new Slider();
            scaleSlider.Minimum = 0.7;
            scaleSlider.Maximum = 1.6;
            scaleSlider.TickFrequency = 0.1;
            scaleSlider.IsSnapToTickEnabled = true;
            scaleSlider.Value = cfg.PetScale;
            scaleSlider.Width = 200;
            scaleSlider.VerticalAlignment = VerticalAlignment.Center;
            scaleSlider.IsMoveToPointEnabled = true;

            scaleValue = Ui.T("", 13, Ui.InkSoft, FontWeights.Normal);
            scaleValue.Width = 64;
            scaleValue.Margin = new Thickness(12, 0, 0, 0);
            scaleValue.VerticalAlignment = VerticalAlignment.Center;

            scaleSlider.ValueChanged += delegate
            {
                scaleValue.Text = scaleSlider.Value.ToString("0.0") + "×";
            };
            scaleValue.Text = scaleSlider.Value.ToString("0.0") + "×";

            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.Children.Add(scaleSlider);
            sp.Children.Add(scaleValue);
            return sp;
        }

        private TextBlock Section(string text)
        {
            TextBlock t = Ui.T(text, 11, Ui.InkSoft, FontWeights.SemiBold);
            t.Margin = new Thickness(2, 16, 0, 6);
            return t;
        }

        private TextBlock Hint(string text)
        {
            TextBlock t = Ui.T(text, 11.5, Ui.InkSoft, FontWeights.Normal);
            t.LineHeight = 18;
            t.Margin = new Thickness(2, 2, 2, 6);
            t.MaxWidth = 380;
            t.HorizontalAlignment = HorizontalAlignment.Left;
            return t;
        }

        private CheckBox Box(string text, bool value)
        {
            CheckBox b = new CheckBox();
            b.Content = text;
            b.IsChecked = value;
            b.FontFamily = Ui.Font;
            b.FontSize = 13;
            b.Foreground = Ui.B(Ui.Ink);
            b.Margin = new Thickness(2, 6, 0, 6);
            return b;
        }

        private Grid Row(string label, FrameworkElement control)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(2, 5, 2, 5);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock t = Ui.T(label, 13, Ui.Ink, FontWeights.Normal);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);

            Grid.SetColumn(control, 1);
            control.HorizontalAlignment = HorizontalAlignment.Left;
            g.Children.Add(control);
            return g;
        }

        private void RestoreDefaults()
        {
            workSlider.Value = 20;
            restSlider.Value = 20;
            scaleSlider.Value = 1.0;
            soundBox.IsChecked = true;
            skipBox.IsChecked = true;
            strictBox.IsChecked = true;
            autoBox.IsChecked = AppConfig.DefaultAutoStart;
        }

        private void Apply()
        {
            cfg.WorkMinutes = (int)Math.Round(workSlider.Value);
            cfg.RestSeconds = (int)Math.Round(restSlider.Value);
            cfg.PetScale = Math.Round(scaleSlider.Value, 2);
            cfg.Sound = soundBox.IsChecked == true;
            cfg.AllowSkip = skipBox.IsChecked == true;
            cfg.Strict = strictBox.IsChecked == true;
            cfg.AutoStart = autoBox.IsChecked == true;
            cfg.Normalize();
            Saved = true;
            Close();
        }
    }
}
