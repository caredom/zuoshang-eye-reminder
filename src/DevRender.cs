using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EyePet
{
    internal static class DevRender
    {
        public static void Run(string dir)
        {
            Directory.CreateDirectory(dir);
            RenderPet(Path.Combine(dir, "pet.png"));
            RenderOverlay(Path.Combine(dir, "overlay.png"));
            RenderSettings(Path.Combine(dir, "settings.png"));
        }

        private static void RenderPet(string path)
        {
            PetSprites sprites = PetSprites.Load();
            Grid host = new Grid();
            host.Width = sprites == null ? 170 : 190 * sprites.Idle.Aspect;
            host.Height = 190;
            host.Background = new SolidColorBrush(Color.FromRgb(0xEB, 0xE3, 0xD7));
            host.Children.Add(sprites == null
                ? (UIElement)PetArtView.Create().Root
                : new Image { Source = sprites.Idle.Frames[0] });
            Save(host, host.Width, host.Height, 3.0, path);
        }

        private static void RenderOverlay(string path)
        {
            BreakWindow bw = new BreakWindow(true, true);
            bw.UpdateUi(17, 0.62);
            FrameworkElement scene = (FrameworkElement)bw.Content;
            bw.Content = null;

            Grid frame = new Grid();
            frame.Width = BreakWindow.SceneWidth;
            frame.Height = BreakWindow.SceneHeight;
            frame.Background = bw.Background;
            frame.Children.Add(scene);
            Save(frame, frame.Width, frame.Height, 1.0, path);
        }

        private static void RenderSettings(string path)
        {
            AppConfig cfg = new AppConfig();
            SettingsWindow sw = new SettingsWindow(cfg);
            FrameworkElement root = (FrameworkElement)sw.Content;
            sw.Content = null;

            root.Measure(new Size(434, double.PositiveInfinity));
            double h = Math.Ceiling(root.DesiredSize.Height) + 36;

            Grid frame = new Grid();
            frame.Width = 470;
            frame.Height = h;
            frame.Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xEB, 0xE1));
            frame.Children.Add(root);
            Save(frame, 470, h, 2.0, path);
        }

        private static void Save(FrameworkElement el, double w, double h, double scale, string path)
        {
            el.Measure(new Size(w, h));
            el.Arrange(new Rect(0, 0, w, h));
            el.UpdateLayout();

            RenderTargetBitmap rtb = new RenderTargetBitmap(
                (int)Math.Round(w * scale),
                (int)Math.Round(h * scale),
                96.0 * scale,
                96.0 * scale,
                PixelFormats.Pbgra32);
            rtb.Render(el);

            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (FileStream fs = new FileStream(path, FileMode.Create))
            {
                enc.Save(fs);
            }
        }
    }
}
