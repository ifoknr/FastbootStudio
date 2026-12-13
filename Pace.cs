using System.Windows;

namespace FastbootEnhance
{
    /// <summary>
    /// How often the background polls (fastboot devices, adb devices, the Download-mode scan)
    /// should run: not at all while the main window is minimised, and one tick in five while no
    /// window of the app is in front. Each poll asks <see cref="Skip"/> on its tick.
    /// </summary>
    static class Pace
    {
        static volatile bool minimised;
        static volatile bool inactive;

        /// <summary>Call once, with the main window, on the UI thread.</summary>
        public static void Attach(Window main)
        {
            main.StateChanged += delegate { minimised = main.WindowState == WindowState.Minimized; };
            Application app = Application.Current;
            if (app != null)
            {
                app.Activated += delegate { inactive = false; };
                app.Deactivated += delegate { inactive = true; };
            }
        }

        /// <summary>
        /// True when this tick of a poll should be skipped. <paramref name="tick"/> is the poll's
        /// own counter, so each poll keeps its own rhythm.
        /// </summary>
        public static bool Skip(ref int tick)
        {
            if (minimised)
                return true;
            if (inactive)
                return ++tick % 5 != 0;
            return false;
        }
    }
}
