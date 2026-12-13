using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FastbootEnhance
{
    /// <summary>
    /// While a job writes to a phone, Windows must not sleep, and should not shut down or sign
    /// out: a write cut half way can leave the phone unable to start. A power request keeps the
    /// computer awake (it is not tied to a thread), and a shutdown block reason names why the
    /// app holds up a shutdown, which App refuses while this is held. <see cref="Busy"/> calls
    /// <see cref="Update"/> whenever its jobs change.
    /// </summary>
    static class KeepAwake
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct ReasonContext
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string SimpleReasonString;
        }

        const uint PowerRequestContextVersion = 0;
        const uint PowerRequestContextSimpleString = 0x1;
        const int PowerRequestSystemRequired = 1;

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr PowerCreateRequest(ref ReasonContext context);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerSetRequest(IntPtr request, int type);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerClearRequest(IntPtr request, int type);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool ShutdownBlockReasonCreate(IntPtr hwnd, string reason);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool ShutdownBlockReasonDestroy(IntPtr hwnd);

        static readonly IntPtr InvalidHandle = new IntPtr(-1);
        static readonly object gate = new object();
        static IntPtr request = IntPtr.Zero;
        static volatile bool held;

        /// <summary>True while a job writes to a phone: sleep is held off and a shutdown is refused.</summary>
        public static bool Holding => held;

        /// <summary>Holds or lets go, from any thread.</summary>
        public static void Update(bool writing)
        {
            lock (gate)
            {
                if (writing == held)
                    return;
                held = writing;
                try
                {
                    if (request == IntPtr.Zero)
                    {
                        ReasonContext reason = new ReasonContext
                        {
                            Version = PowerRequestContextVersion,
                            Flags = PowerRequestContextSimpleString,
                            SimpleReasonString = "Fastboot Studio is writing to a phone",
                        };
                        IntPtr created = PowerCreateRequest(ref reason);
                        request = created == InvalidHandle ? IntPtr.Zero : created;
                    }
                    if (request != IntPtr.Zero)
                    {
                        if (writing)
                            PowerSetRequest(request, PowerRequestSystemRequired);
                        else
                            PowerClearRequest(request, PowerRequestSystemRequired);
                    }
                }
                catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
                {
                    // Not on Windows (the tests): nothing to hold.
                }
            }

            // The reason belongs to the main window and is set from its own thread. Whatever
            // order these arrive in, each applies the state as it is when it runs.
            MainWindow window = MainWindow.THIS;
            if (window == null)
                return;
            try
            {
                window.Dispatcher.BeginInvoke(new Action(applyShutdownReason));
            }
            catch (InvalidOperationException)
            {
                // The window is gone: there is no shutdown left to hold up.
            }
        }

        static void applyShutdownReason()
        {
            MainWindow window = MainWindow.THIS;
            if (window == null)
                return;
            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero)
                return;
            try
            {
                if (held)
                    ShutdownBlockReasonCreate(hwnd, Properties.Resources.shutdown_block_reason);
                else
                    ShutdownBlockReasonDestroy(hwnd);
            }
            catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
            {
            }
        }
    }
}
