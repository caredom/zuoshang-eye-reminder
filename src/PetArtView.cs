using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace EyePet
{
    internal sealed class PetArtView
    {
        public readonly Canvas Root = new Canvas();
        public readonly Canvas Body = new Canvas();
        public readonly TranslateTransform Hop = new TranslateTransform(0, 0);
        public readonly ScaleTransform EyeL = new ScaleTransform(1, 1, 7.5, 9.5);
        public readonly ScaleTransform EyeR = new ScaleTransform(1, 1, 7.5, 9.5);
        public readonly RotateTransform TailSwing = new RotateTransform(0, 120, 160);

        private readonly ScaleTransform breathe = new ScaleTransform(1, 1, 85, 176);
        private Ellipse eyeLDot;
        private Ellipse eyeRDot;
        private Path eyeLHappy;
        private Path eyeRHappy;

        public static PetArtView Create()
        {
            PetArtView v = new PetArtView();

            v.Root.Width = 170;
            v.Root.Height = 190;
            v.Root.Background = Brushes.Transparent;

            Ellipse shadow = new Ellipse();
            shadow.Width = 104;
            shadow.Height = 16;
            RadialGradientBrush sgb = new RadialGradientBrush();
            sgb.GradientStops.Add(new GradientStop(Color.FromArgb(0x44, 0, 0, 0), 0.0));
            sgb.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0, 0, 0), 1.0));
            shadow.Fill = sgb;
            Canvas.SetLeft(shadow, 33);
            Canvas.SetTop(shadow, 167);
            v.Root.Children.Add(shadow);

            v.Body.Width = 170;
            v.Body.Height = 190;

            TransformGroup tg = new TransformGroup();
            tg.Children.Add(v.breathe);
            tg.Children.Add(v.Hop);
            v.Body.RenderTransform = tg;
            v.Root.Children.Add(v.Body);

            // ---- tail ----
            Path tail = new Path();
            PathGeometry tgm = new PathGeometry();
            PathFigure fig = new PathFigure();
            fig.StartPoint = new Point(120, 160);
            fig.Segments.Add(new BezierSegment(new Point(150, 172), new Point(170, 148), new Point(156, 130), true));
            tgm.Figures.Add(fig);
            tail.Data = tgm;
            tail.Stroke = Ui.B(Ui.Cream);
            tail.StrokeThickness = 12;
            tail.StrokeStartLineCap = PenLineCap.Round;
            tail.StrokeEndLineCap = PenLineCap.Round;
            tail.RenderTransform = v.TailSwing;
            v.Body.Children.Add(tail);

            // ---- body ----
            Ellipse body = new Ellipse();
            body.Width = 104;
            body.Height = 86;
            body.Fill = Ui.B(Ui.Cream);
            body.Stroke = Ui.B(Ui.Outline);
            body.StrokeThickness = 2;
            Canvas.SetLeft(body, 33);
            Canvas.SetTop(body, 90);
            v.Body.Children.Add(body);

            Ellipse belly = new Ellipse();
            belly.Width = 64;
            belly.Height = 48;
            belly.Fill = Ui.B(Color.FromRgb(0xFF, 0xFD, 0xF7));
            Canvas.SetLeft(belly, 53);
            Canvas.SetTop(belly, 108);
            v.Body.Children.Add(belly);

            Ellipse pawL = new Ellipse();
            pawL.Width = 30;
            pawL.Height = 20;
            pawL.Fill = Ui.B(Color.FromRgb(0xFF, 0xFD, 0xF7));
            pawL.Stroke = Ui.B(Ui.Outline);
            pawL.StrokeThickness = 2;
            Canvas.SetLeft(pawL, 46);
            Canvas.SetTop(pawL, 152);
            v.Body.Children.Add(pawL);

            Ellipse pawR = new Ellipse();
            pawR.Width = 30;
            pawR.Height = 20;
            pawR.Fill = Ui.B(Color.FromRgb(0xFF, 0xFD, 0xF7));
            pawR.Stroke = Ui.B(Ui.Outline);
            pawR.StrokeThickness = 2;
            Canvas.SetLeft(pawR, 94);
            Canvas.SetTop(pawR, 152);
            v.Body.Children.Add(pawR);

            // ---- ears ----
            v.AddEar("M 36,46 L 42,18 L 76,28 Z", "M 46,40 L 49,27 L 66,33 Z");
            v.AddEar("M 134,46 L 128,18 L 94,28 Z", "M 124,40 L 121,27 L 104,33 Z");

            // ---- head ----
            Ellipse head = new Ellipse();
            head.Width = 108;
            head.Height = 98;
            head.Fill = Ui.B(Ui.Cream);
            head.Stroke = Ui.B(Ui.Outline);
            head.StrokeThickness = 2;
            Canvas.SetLeft(head, 31);
            Canvas.SetTop(head, 16);
            v.Body.Children.Add(head);

            // ---- blush ----
            Ellipse blushL = new Ellipse();
            blushL.Width = 20;
            blushL.Height = 10;
            blushL.Fill = Ui.A(Ui.Blush, 0x66);
            Canvas.SetLeft(blushL, 46);
            Canvas.SetTop(blushL, 83);
            v.Body.Children.Add(blushL);

            Ellipse blushR = new Ellipse();
            blushR.Width = 20;
            blushR.Height = 10;
            blushR.Fill = Ui.A(Ui.Blush, 0x66);
            Canvas.SetLeft(blushR, 104);
            Canvas.SetTop(blushR, 83);
            v.Body.Children.Add(blushR);

            // ---- eyes ----
            v.eyeLDot = new Ellipse();
            v.eyeLDot.Width = 15;
            v.eyeLDot.Height = 19;
            v.eyeLDot.Fill = Ui.B(Ui.Ink);
            v.eyeLDot.RenderTransform = v.EyeL;
            Canvas.SetLeft(v.eyeLDot, 60.5);
            Canvas.SetTop(v.eyeLDot, 60.5);
            v.Body.Children.Add(v.eyeLDot);

            v.eyeRDot = new Ellipse();
            v.eyeRDot.Width = 15;
            v.eyeRDot.Height = 19;
            v.eyeRDot.Fill = Ui.B(Ui.Ink);
            v.eyeRDot.RenderTransform = v.EyeR;
            Canvas.SetLeft(v.eyeRDot, 94.5);
            Canvas.SetTop(v.eyeRDot, 60.5);
            v.Body.Children.Add(v.eyeRDot);

            Ellipse glL = new Ellipse();
            glL.Width = 5;
            glL.Height = 5;
            glL.Fill = Ui.A(Colors.White, 0xE6);
            Canvas.SetLeft(glL, 63);
            Canvas.SetTop(glL, 63.5);
            v.Body.Children.Add(glL);

            Ellipse glR = new Ellipse();
            glR.Width = 5;
            glR.Height = 5;
            glR.Fill = Ui.A(Colors.White, 0xE6);
            Canvas.SetLeft(glR, 97);
            Canvas.SetTop(glR, 63.5);
            v.Body.Children.Add(glR);

            v.eyeLHappy = new Path();
            v.eyeLHappy.Data = Geometry.Parse("M 0,9 Q 8,0 16,9");
            v.eyeLHappy.Stroke = Ui.B(Ui.Ink);
            v.eyeLHappy.StrokeThickness = 3.4;
            v.eyeLHappy.StrokeStartLineCap = PenLineCap.Round;
            v.eyeLHappy.StrokeEndLineCap = PenLineCap.Round;
            v.eyeLHappy.Visibility = Visibility.Collapsed;
            Canvas.SetLeft(v.eyeLHappy, 60);
            Canvas.SetTop(v.eyeLHappy, 62);
            v.Body.Children.Add(v.eyeLHappy);

            v.eyeRHappy = new Path();
            v.eyeRHappy.Data = Geometry.Parse("M 0,9 Q 8,0 16,9");
            v.eyeRHappy.Stroke = Ui.B(Ui.Ink);
            v.eyeRHappy.StrokeThickness = 3.4;
            v.eyeRHappy.StrokeStartLineCap = PenLineCap.Round;
            v.eyeRHappy.StrokeEndLineCap = PenLineCap.Round;
            v.eyeRHappy.Visibility = Visibility.Collapsed;
            Canvas.SetLeft(v.eyeRHappy, 94);
            Canvas.SetTop(v.eyeRHappy, 62);
            v.Body.Children.Add(v.eyeRHappy);

            // ---- nose ----
            Path nose = new Path();
            nose.Data = Geometry.Parse("M 80,80 L 90,80 L 85,87 Z");
            nose.Fill = Ui.B(Color.FromRgb(0xE8, 0x9B, 0x93));
            nose.Stroke = Ui.B(Color.FromRgb(0xE8, 0x9B, 0x93));
            nose.StrokeThickness = 1;
            nose.StrokeLineJoin = PenLineJoin.Round;
            v.Body.Children.Add(nose);

            // ---- mouth ----
            Path mouth = new Path();
            PathGeometry mg = new PathGeometry();
            PathFigure mf = new PathFigure();
            mf.StartPoint = new Point(76, 90);
            mf.Segments.Add(new QuadraticBezierSegment(new Point(80, 95), new Point(85, 90), true));
            mf.Segments.Add(new QuadraticBezierSegment(new Point(90, 95), new Point(94, 90), true));
            mg.Figures.Add(mf);
            mouth.Data = mg;
            mouth.Stroke = Ui.B(Color.FromRgb(0xC5, 0x8E, 0x74));
            mouth.StrokeThickness = 2;
            mouth.StrokeStartLineCap = PenLineCap.Round;
            mouth.StrokeEndLineCap = PenLineCap.Round;
            v.Body.Children.Add(mouth);

            return v;
        }

        private void AddEar(string outer, string inner)
        {
            Path ear = new Path();
            ear.Data = Geometry.Parse(outer);
            ear.Fill = Ui.B(Ui.Cream);
            ear.Stroke = Ui.B(Ui.Cream);
            ear.StrokeThickness = 9;
            ear.StrokeLineJoin = PenLineJoin.Round;
            Body.Children.Add(ear);

            Path inside = new Path();
            inside.Data = Geometry.Parse(inner);
            inside.Fill = Ui.A(Ui.Blush, 0x88);
            Body.Children.Add(inside);
        }

        public void StartAnimations()
        {
            DoubleAnimation by = new DoubleAnimation(1.0, 1.028, TimeSpan.FromSeconds(1.8));
            by.AutoReverse = true;
            by.RepeatBehavior = RepeatBehavior.Forever;
            SineEase se = new SineEase();
            se.EasingMode = EasingMode.EaseInOut;
            by.EasingFunction = se;
            breathe.BeginAnimation(ScaleTransform.ScaleYProperty, by);

            DoubleAnimation bx = new DoubleAnimation(1.0, 0.994, TimeSpan.FromSeconds(1.8));
            bx.AutoReverse = true;
            bx.RepeatBehavior = RepeatBehavior.Forever;
            bx.EasingFunction = se;
            breathe.BeginAnimation(ScaleTransform.ScaleXProperty, bx);

            DoubleAnimation tw = new DoubleAnimation(-7, 10, TimeSpan.FromSeconds(1.3));
            tw.AutoReverse = true;
            tw.RepeatBehavior = RepeatBehavior.Forever;
            SineEase te = new SineEase();
            te.EasingMode = EasingMode.EaseInOut;
            tw.EasingFunction = te;
            TailSwing.BeginAnimation(RotateTransform.AngleProperty, tw);
        }

        public void Blink()
        {
            DoubleAnimationUsingKeyFrames a = new DoubleAnimationUsingKeyFrames();
            a.Duration = TimeSpan.FromMilliseconds(210);
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromPercent(0.0)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0.08, KeyTime.FromPercent(0.45)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0.08, KeyTime.FromPercent(0.55)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromPercent(1.0)));
            EyeL.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            EyeR.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        public void HopOnce()
        {
            HopTransform(Hop);
        }

        public static void HopTransform(TranslateTransform hop)
        {
            DoubleAnimationUsingKeyFrames a = new DoubleAnimationUsingKeyFrames();
            a.Duration = TimeSpan.FromMilliseconds(430);
            SineEase up = new SineEase();
            up.EasingMode = EasingMode.EaseOut;
            SineEase down = new SineEase();
            down.EasingMode = EasingMode.EaseIn;
            a.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0.0)));
            a.KeyFrames.Add(new EasingDoubleKeyFrame(-18, KeyTime.FromPercent(0.38), up));
            a.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1.0), down));
            hop.BeginAnimation(TranslateTransform.YProperty, a);
        }

        public void SetHappy(bool happy)
        {
            eyeLDot.Visibility = happy ? Visibility.Collapsed : Visibility.Visible;
            eyeRDot.Visibility = happy ? Visibility.Collapsed : Visibility.Visible;
            eyeLHappy.Visibility = happy ? Visibility.Visible : Visibility.Collapsed;
            eyeRHappy.Visibility = happy ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
