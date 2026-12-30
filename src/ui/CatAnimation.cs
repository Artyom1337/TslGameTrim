using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TslGameTrim
{
    /// <summary>The cat on the support button licks its lips from time to time. It rests while nobody can see it.</summary>
    public sealed class CatAnimation
    {
        private const int Frames = 6;
        private static readonly int[] Order = { 0, 1, 2, 3, 4, 1, 5 };
        private static readonly int[] Milliseconds = { 2600, 130, 170, 280, 170, 130, 1100 };

        private readonly CroppedBitmap[] frames = new CroppedBitmap[Frames];
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Image image;
        private readonly Window window;
        private int step;

        public CatAnimation(BitmapSource strip, Image target, Window owner)
        {
            image = target;
            window = owner;
            int width = strip.PixelWidth / Frames;
            for (int i = 0; i < Frames; i++)
            {
                frames[i] = new CroppedBitmap(strip, new Int32Rect(i * width, 0, width, strip.PixelHeight));
                frames[i].Freeze();
            }
            image.Source = frames[0];
            timer.Tick += delegate { Next(); };
            timer.Interval = TimeSpan.FromMilliseconds(Milliseconds[0]);
            window.StateChanged += delegate { StartOrStop(); };
            window.IsVisibleChanged += delegate { StartOrStop(); };
        }

        public void Stop() { timer.Stop(); }

        private void StartOrStop()
        {
            bool seen = window.IsVisible && window.WindowState != WindowState.Minimized;
            if (seen && SystemParameters.ClientAreaAnimation) timer.Start(); else timer.Stop();
        }

        private void Next()
        {
            step = (step + 1) % Order.Length;
            image.Source = frames[Order[step]];
            timer.Interval = TimeSpan.FromMilliseconds(Milliseconds[step]);
        }
    }
}
