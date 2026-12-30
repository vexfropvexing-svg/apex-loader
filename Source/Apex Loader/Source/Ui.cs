using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace ApexLoader
{
    /// <summary>What the app and the installer share: loading a window, its look and its movement.</summary>
    static class Ui
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int what, ref int value, int size);

        public static string Text(string name)
        {
            using (var s = typeof(Ui).Assembly.GetManifestResourceStream(name)) using (var r = new StreamReader(s)) return r.ReadToEnd();
        }

        public static Window Load(string name)
        {
            // The styles go in front, so the window can already use them while it is read
            Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Text("Style.xaml")));
            var w = (Window)XamlReader.Parse(Text(name));
            using (var s = typeof(Ui).Assembly.GetManifestResourceStream("Icon.ico")) w.Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            w.SourceInitialized += (a, b) => { int round = 2, dark = 1; var h = new WindowInteropHelper(w).Handle; DwmSetWindowAttribute(h, 33, ref round, 4); DwmSetWindowAttribute(h, 20, ref dark, 4); };
            w.Loaded += (a, b) => Rise((FrameworkElement)w.Content, 14);
            return w;
        }

        public static T Get<T>(this Window w, string name) where T : class => (T)w.FindName(name);
        public static Brush Brush(string name) => (Brush)Application.Current.FindResource(name);
        public static Style Style(string name) => (Style)Application.Current.FindResource(name);

        /// <summary>Whether somebody switched the movement off.</summary>
        public static bool Still;

        /// <summary>Comes up a little and fades in.</summary>
        public static void Rise(FrameworkElement e, double from, double delay = 0)
        {
            if (Still) { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 1; e.RenderTransform = null; return; }
            var move = new TranslateTransform(0, from); e.RenderTransform = move; e.Opacity = 0;
            var start = TimeSpan.FromSeconds(delay); var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.22)) { BeginTime = start });
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(from, 0, TimeSpan.FromSeconds(0.3)) { BeginTime = start, EasingFunction = ease });
        }

        public static ImageSource Picture(string file, int width)
        {
            if (file == null) return null;
            try { var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = width; b.UriSource = new Uri(file); b.EndInit(); b.Freeze(); return b; }
            catch (Exception e) when (e is IOException || e is NotSupportedException || e is UnauthorizedAccessException) { return null; }
        }

#if TEST
        /// <summary>A picture of the window for the test.</summary>
        public static void Shot(Window w, string file)
        {
            var root = (FrameworkElement)w.Content; root.UpdateLayout();
            var r = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            var d = new DrawingVisual(); using (var c = d.RenderOpen()) { var all = new Rect(0, 0, root.ActualWidth, root.ActualHeight); c.DrawRectangle(w.Background, null, all); c.DrawRectangle(new VisualBrush(root), null, all); }
            r.Render(d); var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(file)) p.Save(f);
        }
#endif
    }
}
