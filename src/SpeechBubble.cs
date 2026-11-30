using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace EyePet
{
    public sealed class SpeechBubble : Window
    {
        private readonly TextBlock label;
        private readonly DispatcherTimer hideTimer;
        private PetWindow owner;

        public SpeechBubble()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Focusable = false;

            label = Ui.T("", 13, Ui.Ink, FontWeights.Normal);
            label.MaxWidth = 230;
            label.LineHeight = 20;
            label.TextWrapping = TextWrapping.Wrap;

            Border card = new Border();
            card.Background = new SolidColorBrush(Color.FromArgb(0xFA, 0xFF, 0xFF, 0xFF));
            card.CornerRadius = new CornerRadius(14);
            card.Padding = new Thickness(14, 9, 14, 9);
            card.BorderBrush = Ui.B(Ui.Outline);
            card.BorderThickness = new Thickness(1);
            card.Effect = Ui.Shadow(14, 3, 0.22);
            card.Child = label;

            StackPanel sp = new StackPanel();
            sp.Children.Add(card);
            Content = sp;

            hideTimer = new DispatcherTimer();
            hideTimer.Tick += delegate
            {
                hideTimer.Stop();
                HideNow();
            };
        }

        public bool IsShowing { get { return IsVisible; } }

        public void ShowText(string value, PetWindow pet, int seconds)
        {
            owner = pet;
            label.Text = value;
            if (!IsVisible)
            {
                Opacity = 1;
                Show();
            }
            UpdateLayout();
            Place();
            hideTimer.Stop();
            hideTimer.Interval = TimeSpan.FromSeconds(seconds);
            hideTimer.Start();
        }

        public void UpdateText(string value)
        {
            if (!IsVisible) return;
            if (label.Text == value) return;
            label.Text = value;
            UpdateLayout();
            Place();
            if (hideTimer.IsEnabled)
            {
                hideTimer.Stop();
                hideTimer.Interval = TimeSpan.FromSeconds(30);
                hideTimer.Start();
            }
        }

        public void Reposition()
        {
            if (!IsVisible) return;
            UpdateLayout();
            Place();
        }

        public void HideNow()
        {
            hideTimer.Stop();
            Hide();
            owner = null;
        }

        private void Place()
        {
            if (owner == null) return;
            double w = ActualWidth;
            double h = ActualHeight;
            double x = owner.Left + (owner.Width - w) / 2.0;
            double y = owner.Top - h - 10;
            double top = SystemParameters.VirtualScreenTop + 4;
            if (y < top) y = owner.Top + owner.Height + 10;
            double left = SystemParameters.VirtualScreenLeft + 4;
            double right = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - w - 4;
            if (x > right) x = right;
            if (x < left) x = left;
            Left = x;
            Top = y;
        }
    }
}
