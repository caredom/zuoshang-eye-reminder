using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace EyePet
{
    internal sealed class Sprite
    {
        public readonly List<BitmapSource> Frames = new List<BitmapSource>();
        public readonly List<int> Delays = new List<int>();

        public bool Animated { get { return Frames.Count > 1; } }

        public double Aspect
        {
            get
            {
                if (Frames.Count == 0) return 1.0;
                if (Frames[0].PixelHeight == 0) return 1.0;
                return (double)Frames[0].PixelWidth / (double)Frames[0].PixelHeight;
            }
        }
    }

    internal sealed class PetSprites
    {
        public Sprite Idle;
        public Sprite Rest;
        public Sprite Click;

        public bool HasClick { get { return Click != null && Click != Idle; } }

        public static PetSprites Load()
        {
            foreach (string root in Roots())
            {
                try
                {
                    if (!Directory.Exists(root)) continue;
                    Sprite idle = LoadSprite(Path.Combine(root, "idle"));
                    if (idle == null) continue;

                    PetSprites set = new PetSprites();
                    set.Idle = idle;
                    Sprite rest = LoadSprite(Path.Combine(root, "rest"));
                    set.Rest = rest == null ? idle : rest;
                    set.Click = LoadSprite(Path.Combine(root, "click"));
                    return set;
                }
                catch { }
            }
            Sprite builtIn = ZuoshangSprite.Load();
            return builtIn == null ? null : new PetSprites { Idle = builtIn, Rest = builtIn };
        }

        private static IEnumerable<string> Roots()
        {
            yield return Path.Combine(AppConfig.Folder, "pet");
            yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet");
        }

        private static Sprite LoadSprite(string basePath)
        {
            if (File.Exists(basePath + ".gif")) return LoadGif(basePath + ".gif");
            if (File.Exists(basePath + ".png")) return Single(LoadBitmap(basePath + ".png"));
            if (File.Exists(basePath + ".jpg")) return Single(LoadBitmap(basePath + ".jpg"));

            if (Directory.Exists(basePath))
            {
                string[] files = Directory.GetFiles(basePath, "*.png");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                if (files.Length == 0) return null;

                Sprite s = new Sprite();
                foreach (string f in files)
                {
                    s.Frames.Add(LoadBitmap(f));
                    s.Delays.Add(100);
                }
                return s;
            }
            return null;
        }

        private static Sprite Single(BitmapSource bmp)
        {
            Sprite s = new Sprite();
            s.Frames.Add(bmp);
            s.Delays.Add(1000);
            return s;
        }

        private static Sprite LoadGif(string path)
        {
            Sprite s = new Sprite();
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                GifBitmapDecoder dec = new GifBitmapDecoder(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                foreach (BitmapFrame frame in dec.Frames)
                {
                    BitmapSource src = frame;
                    if (src.CanFreeze) src.Freeze();
                    s.Frames.Add(src);

                    int delay = 100;
                    try
                    {
                        BitmapMetadata md = frame.Metadata as BitmapMetadata;
                        if (md != null)
                        {
                            object v = md.GetQuery("/grctlext/Delay");
                            if (v is ushort) delay = ((ushort)v) * 10;
                        }
                    }
                    catch { }
                    if (delay < 20) delay = 100;
                    s.Delays.Add(delay);
                }
            }
            if (s.Frames.Count == 0) return null;
            return s;
        }

        private static BitmapSource LoadBitmap(string path)
        {
            BitmapImage bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
    }

    internal sealed class SpritePlayer
    {
        private readonly Image target;
        private readonly DispatcherTimer timer;
        private Sprite current;
        private int index;
        private bool playOnce;
        private Action onComplete;
        private bool visible;

        public SpritePlayer(Image target)
        {
            this.target = target;
            timer = new DispatcherTimer();
            timer.Tick += OnTick;
        }

        public void Play(Sprite sprite)
        {
            Start(sprite, false, null);
        }

        public void PlayOnce(Sprite sprite, Action completed)
        {
            Start(sprite, true, completed);
        }

        private void Start(Sprite sprite, bool once, Action completed)
        {
            timer.Stop();
            current = sprite;
            index = 0;
            playOnce = once;
            onComplete = completed;

            if (sprite == null || sprite.Frames.Count == 0) return;
            target.Source = sprite.Frames[0];
            if (sprite.Animated)
            {
                timer.Interval = TimeSpan.FromMilliseconds(sprite.Delays[0]);
                if (visible) timer.Start();
            }
            else if (once && completed != null)
            {
                completed();
            }
        }

        public void SetVisible(bool value)
        {
            visible = value;
            if (!visible) timer.Stop();
            else if (current != null && current.Animated && index < current.Frames.Count) timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            timer.Stop();
            if (current == null) return;

            index++;
            if (index >= current.Frames.Count)
            {
                if (playOnce)
                {
                    Action cb = onComplete;
                    playOnce = false;
                    onComplete = null;
                    if (cb != null) cb();
                    return;
                }
                index = 0;
            }

            target.Source = current.Frames[index];
            timer.Interval = TimeSpan.FromMilliseconds(current.Delays[index]);
            timer.Start();
        }
    }
}
