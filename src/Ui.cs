using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace EyePet
{
    internal static class Ui
    {
        public static readonly FontFamily Font = new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Segoe UI");

        public static readonly Color Cream = Color.FromRgb(0xFF, 0xF6, 0xE9);
        public static readonly Color CreamDeep = Color.FromRgb(0xF7, 0xE6, 0xCD);
        public static readonly Color Outline = Color.FromRgb(0xE7, 0xD0, 0xAF);
        public static readonly Color Ink = Color.FromRgb(0x4A, 0x3B, 0x32);
        public static readonly Color InkSoft = Color.FromRgb(0x8C, 0x7B, 0x6E);
        public static readonly Color Blush = Color.FromRgb(0xF3, 0xAF, 0xA4);
        public static readonly Color Peach = Color.FromRgb(0xE8, 0x9B, 0x7C);
        public static readonly Color Mint = Color.FromRgb(0x8F, 0xE3, 0xC8);
        public static readonly Color Paper = Color.FromRgb(0xFB, 0xF7, 0xF0);

        public static SolidColorBrush B(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static SolidColorBrush A(Color c, byte alpha)
        {
            SolidColorBrush b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        public static TextBlock T(string text, double size, Color color, FontWeight weight)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontFamily = Font;
            t.FontSize = size;
            t.Foreground = B(color);
            t.FontWeight = weight;
            t.TextWrapping = TextWrapping.Wrap;
            return t;
        }

        public static DropShadowEffect Shadow(double blur, double depth, double opacity)
        {
            DropShadowEffect e = new DropShadowEffect();
            e.BlurRadius = blur;
            e.ShadowDepth = depth;
            e.Opacity = opacity;
            e.Direction = 270;
            e.Color = Colors.Black;
            return e;
        }

        public static Border Card(UIElement child, double radius)
        {
            Border b = new Border();
            b.Background = B(Paper);
            b.CornerRadius = new CornerRadius(radius);
            b.BorderBrush = B(Outline);
            b.BorderThickness = new Thickness(1);
            b.Effect = Shadow(24, 4, 0.18);
            b.Child = child;
            return b;
        }

        public static Border Pill(string text, Action onClick)
        {
            TextBlock tb = T(text, 13, Colors.White, FontWeights.Normal);
            tb.HorizontalAlignment = HorizontalAlignment.Center;
            Border bd = new Border();
            bd.CornerRadius = new CornerRadius(19);
            bd.Background = A(Colors.White, 0x18);
            bd.BorderBrush = A(Colors.White, 0x33);
            bd.BorderThickness = new Thickness(1);
            bd.Padding = new Thickness(20, 9, 20, 9);
            bd.Child = tb;
            bd.Cursor = Cursors.Hand;
            bd.MouseEnter += delegate { bd.Background = A(Colors.White, 0x2E); };
            bd.MouseLeave += delegate { bd.Background = A(Colors.White, 0x18); };
            bd.MouseLeftButtonUp += delegate { if (onClick != null) onClick(); };
            return bd;
        }

        public static Button Btn(string text, bool primary)
        {
            Button b = new Button();
            b.Content = text;
            b.FontFamily = Font;
            b.FontSize = 13;
            b.Padding = new Thickness(20, 7, 20, 7);
            b.Cursor = Cursors.Hand;
            b.BorderThickness = new Thickness(1);
            if (primary)
            {
                b.Background = B(Peach);
                b.Foreground = Brushes.White;
                b.BorderBrush = B(Peach);
            }
            else
            {
                b.Background = Brushes.White;
                b.Foreground = B(Ink);
                b.BorderBrush = B(Outline);
            }
            return b;
        }
    }
}
