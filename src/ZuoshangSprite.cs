using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EyePet
{
    internal static class ZuoshangSprite
    {
        private const int ArtWidth = 1133;
        private const int TextureWidth = 380;
        private const double Scale = (double)TextureWidth / ArtWidth;
        private const int CropLeft = 25;
        private const int FrameWidth = 288;
        private const int SwayFrames = 24;

        public static Sprite Load()
        {
            BitmapImage bitmap = new BitmapImage();
            using (Stream stream = typeof(ZuoshangSprite).Assembly.GetManifestResourceStream("EyePet.Zuoshang.png"))
            {
                if (stream == null) return null;
                bitmap.BeginInit();
                bitmap.StreamSource = stream;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = TextureWidth;
                bitmap.EndInit();
            }

            BitmapSource texture = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);
            int height = texture.PixelHeight;
            byte[] pixels = new byte[TextureWidth * height * 4];
            texture.CopyPixels(pixels, TextureWidth * 4, 0);

            Sprite idle = new Sprite();
            for (int frame = 0; frame < SwayFrames; frame++)
            {
                idle.Frames.Add(RenderFrame(pixels, height, Sway(frame), 1.0));
                idle.Delays.Add(120);
            }

            // Blink once in two hair cycles. Share the open-eye frames between cycles.
            for (int frame = 0; frame < SwayFrames; frame++)
            {
                if (frame == 11)
                {
                    idle.Frames.Add(RenderFrame(pixels, height, Sway(frame), 0.48));
                    idle.Delays.Add(45);
                    idle.Frames.Add(RenderFrame(pixels, height, Sway(frame), 0.12));
                    idle.Delays.Add(70);
                    idle.Frames.Add(RenderFrame(pixels, height, Sway(frame), 0.48));
                    idle.Delays.Add(45);
                }
                else
                {
                    idle.Frames.Add(idle.Frames[frame]);
                    idle.Delays.Add(120);
                }
            }
            return idle;
        }

        private static double Sway(int frame)
        {
            return Math.Sin(2.0 * Math.PI * frame / SwayFrames);
        }

        private static BitmapSource RenderFrame(byte[] source, int height, double sway, double eyesOpen)
        {
            int stride = FrameWidth * 4;
            byte[] pixels = new byte[stride * height];
            for (int y = 0; y < height; y++)
            {
                double artY = y / Scale;
                double hairReach = Ease((artY - 350) / 230) * Ease((940 - artY) / 190);
                for (int x = 0; x < FrameWidth; x++)
                {
                    int textureX = x + CropLeft;
                    double artX = textureX / Scale;
                    // The loose strands are left of the shoulder. Fade motion toward the roots.
                    double movement = 29 * sway * hairReach * Ease((326 - artX) / 140);
                    int sampleX = textureX - (int)Math.Round(movement * Scale);
                    int sampleY = y;
                    if (eyesOpen < 1.0 && artY >= 337 && artY <= 390)
                    {
                        double eyeY = BlinkRow(artX, artY, eyesOpen, 592, 662, 345, 356, 376, 377);
                        eyeY = BlinkRow(artX, eyeY, eyesOpen, 705, 752, 355, 340, 379, 370);
                        sampleY = (int)Math.Round(eyeY * Scale);
                    }
                    Buffer.BlockCopy(source, (sampleY * TextureWidth + sampleX) * 4, pixels, y * stride + x * 4, 4);
                }
            }

            BitmapSource frame = BitmapSource.Create(FrameWidth, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
            frame.Freeze();
            return frame;
        }

        // Coordinates are measured on the 1133 px source portrait. Compress each eye
        // around its lid while keeping the surrounding skin and brows anchored.
        private static double BlinkRow(double x, double y, double open, double left, double right,
            double topLeft, double topRight, double bottomLeft, double bottomRight)
        {
            if (x <= left || x >= right) return y;
            double t = (x - left) / (right - left);
            double top = topLeft + t * (topRight - topLeft);
            double bottom = bottomLeft + t * (bottomRight - bottomLeft);
            double center = top + 0.65 * (bottom - top);
            double amount = 1 - (1 - open) * Ease(Math.Min(x - left, right - x) / 8);
            double lidTop = center + (top - center) * amount;
            double lidBottom = center + (bottom - center) * amount;
            double outerTop = top - 3;
            double outerBottom = bottom + 8;
            if (y <= outerTop || y >= outerBottom) return y;
            if (y < lidTop) return outerTop + (y - outerTop) * (top - outerTop) / (lidTop - outerTop);
            if (y > lidBottom) return bottom + (y - lidBottom) * (outerBottom - bottom) / (outerBottom - lidBottom);
            return center + (y - center) / amount;
        }

        private static double Ease(double value)
        {
            double t = Math.Max(0, Math.Min(1, value));
            return t * t * (3 - 2 * t);
        }
    }
}
