using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NexusPcCare
{
    internal static class UiAnimation
    {
        public const int MessageDuration = 220;
        public const int HoverDuration = 120;
        public const int SidebarDuration = 190;
        private const int FrameInterval = 16;
        private const uint SpiGetClientAreaAnimation = 0x1042;

        public static bool IsEnabled()
        {
            bool enabled;
            return !SystemInformation.HighContrast
                && SystemParametersInfo(SpiGetClientAreaAnimation, 0, out enabled, 0)
                && enabled;
        }

        public static void Run(Control owner, int duration, Action<double> frame, Action completed)
        {
            if (owner == null || owner.IsDisposed || frame == null) return;
            Form form = owner as Form;
            if (form == null) form = owner.FindForm();
            if (duration < 1 || !IsEnabled() || (form != null && form.WindowState == FormWindowState.Minimized))
            {
                frame(1.0);
                if (completed != null && !owner.IsDisposed) completed();
                return;
            }

            Timer timer = new Timer();
            timer.Interval = FrameInterval;
            Stopwatch clock = Stopwatch.StartNew();
            bool finished = false;
            EventHandler tick = null;
            EventHandler disposed = null;
            EventHandler resized = null;
            Action<bool> finish = null;

            finish = delegate(bool complete)
            {
                if (finished) return;
                finished = true;
                timer.Stop();
                if (tick != null) timer.Tick -= tick;
                owner.Disposed -= disposed;
                if (form != null) form.Resize -= resized;
                timer.Dispose();
                if (complete && !owner.IsDisposed)
                {
                    frame(1.0);
                    if (completed != null) completed();
                }
            };

            tick = delegate
            {
                if (owner.IsDisposed)
                {
                    finish(false);
                    return;
                }
                if (form != null && form.WindowState == FormWindowState.Minimized)
                {
                    finish(true);
                    return;
                }
                double fraction = Math.Min(1.0, clock.Elapsed.TotalMilliseconds / duration);
                frame(1.0 - Math.Pow(1.0 - fraction, 3));
                if (fraction >= 1.0) finish(true);
            };
            disposed = delegate { finish(false); };
            resized = delegate
            {
                if (form != null && form.WindowState == FormWindowState.Minimized) finish(true);
            };
            owner.Disposed += disposed;
            if (form != null) form.Resize += resized;
            timer.Tick += tick;
            frame(0.0);
            timer.Start();
        }

        public static Color Blend(Color from, Color to, double amount)
        {
            amount = Math.Max(0.0, Math.Min(1.0, amount));
            return Color.FromArgb(
                (int)Math.Round(from.A + (to.A - from.A) * amount),
                (int)Math.Round(from.R + (to.R - from.R) * amount),
                (int)Math.Round(from.G + (to.G - from.G) * amount),
                (int)Math.Round(from.B + (to.B - from.B) * amount));
        }

        public static void PulseBorder(RoundedPanel panel, Color accent, int duration)
        {
            if (panel == null || panel.IsDisposed) return;
            Color original = panel.BorderColor;
            Run(panel, duration, delegate(double progress)
            {
                double pulse = progress < 0.5 ? progress * 2.0 : (1.0 - progress) * 2.0;
                panel.BorderColor = Blend(original, accent, pulse);
            }, delegate
            {
                if (!panel.IsDisposed) panel.BorderColor = original;
            });
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint flags);
    }

    internal sealed class FadeSnapshot : Control
    {
        private Bitmap snapshot;
        private double alpha;

        public double Alpha
        {
            get { return alpha; }
            set
            {
                alpha = Math.Max(0.0, Math.Min(1.0, value));
                Invalidate();
            }
        }

        private FadeSnapshot(Bitmap image)
        {
            snapshot = image;
            alpha = 0.0;
            TabStop = false;
            Enabled = false;
            BackColor = Color.Transparent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        }

        public static FadeSnapshot Create(Control source)
        {
            if (source == null || source.IsDisposed || source.Width < 1 || source.Height < 1) return null;
            Bitmap image = new Bitmap(source.Width, source.Height);
            try
            {
                source.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                return new FadeSnapshot(image);
            }
            catch (ArgumentException)
            {
                image.Dispose();
                return null;
            }
            catch (ExternalException)
            {
                image.Dispose();
                return null;
            }
            catch (InvalidOperationException)
            {
                image.Dispose();
                return null;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (snapshot == null || alpha <= 0.0) return;
            using (ImageAttributes attributes = new ImageAttributes())
            {
                ColorMatrix matrix = new ColorMatrix();
                matrix.Matrix33 = (float)alpha;
                attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                e.Graphics.DrawImage(snapshot, ClientRectangle, 0, 0, snapshot.Width, snapshot.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && snapshot != null)
            {
                snapshot.Dispose();
                snapshot = null;
            }
            base.Dispose(disposing);
        }
    }
}
