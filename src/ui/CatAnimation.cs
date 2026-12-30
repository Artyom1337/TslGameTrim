using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TslGameTrim
{
    /// <summary>
    /// The cat on the support button: each time the window opens it does something else.
    /// It rests while nobody can see it.
    /// </summary>
    public sealed class CatAnimation
    {
        private const int Frames = 6;

        // The picture is assets\cats\<name>.png with six square frames.
        private sealed class Scene
        {
            public string Name;
            public int[] Order, Milliseconds;
        }

        private static readonly Scene[] Scenes = {
            new Scene { Name = "lick", Order = new[] { 0, 1, 2, 3, 4, 1, 5 }, Milliseconds = new[] { 2600, 130, 170, 280, 170, 130, 1100 } },
            new Scene { Name = "sleep", Order = new[] { 0, 1, 0, 1, 0, 1, 2, 3, 1, 5 }, Milliseconds = new[] { 1500, 1100, 1500, 1100, 1500, 400, 900, 500, 300, 700 } },
            new Scene { Name = "play", Order = new[] { 0, 1, 2, 3, 4, 5 }, Milliseconds = new[] { 1700, 160, 160, 380, 420, 900 } },
            new Scene { Name = "groom", Order = new[] { 0, 1, 2, 3, 1, 2, 3, 4, 5 }, Milliseconds = new[] { 900, 220, 200, 320, 220, 200, 320, 1300, 1500 } }
        };
        private static readonly Random Dice = new Random();
        private static int last = -1;

        private readonly Scene scene;

        private readonly CroppedBitmap[] frames = new CroppedBitmap[Frames];
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly Image image;
        private readonly Window window;
        private int step;

        public CatAnimation(Func<string, BitmapSource> load, Image target, Window owner)
        {
            int next = Dice.Next(last < 0 ? Scenes.Length : Scenes.Length - 1);
            if (last >= 0 && next >= last) next++;      // never the same twice in a row
            last = next;
            scene = Scenes[next];
            BitmapSource strip = load("cat." + scene.Name + ".png");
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
            timer.Interval = TimeSpan.FromMilliseconds(scene.Milliseconds[0]);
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
            step = (step + 1) % scene.Order.Length;
            image.Source = frames[scene.Order[step]];
            timer.Interval = TimeSpan.FromMilliseconds(scene.Milliseconds[step]);
        }
    }
}
