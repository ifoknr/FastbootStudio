using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;

namespace FastbootEnhance
{
    /// <summary>
    /// The interface languages and the one in use. The choice is stored in
    /// %APPDATA%\Fastboot Studio\settings.json; without one the app follows Windows.
    /// It is applied once, before any window exists, so changing it needs a restart.
    /// </summary>
    static class Languages
    {
        public sealed class Option
        {
            public Option(string code, string nativeName)
            {
                Code = code;
                NativeName = nativeName;
            }

            public string Code { get; }

            /// <summary>The language's own name, so a user can find it whatever is showing.</summary>
            public string NativeName { get; }
        }

        public static readonly Option[] All =
        {
            new Option("en", "English"),
            new Option("ar", "العربية"),
            new Option("zh-CN", "简体中文"),
            new Option("ja-JP", "日本語"),
            new Option("ko-KR", "한국어"),
        };

        /// <summary>The languages Settings and the tour offer: every one whose translation is complete.</summary>
        public static readonly Option[] Offered = All;

        /// <summary>For automated runs: overrides the saved choice without touching it.</summary>
        const string OverrideVariable = "FASTBOOT_STUDIO_LANG";

        public static CultureInfo Current { get; private set; } = CultureInfo.CurrentUICulture;

        /// <summary>The option matching the language in use, English when none does.</summary>
        public static Option CurrentOption =>
            All.FirstOrDefault(o => string.Equals(o.Code, Current.Name, StringComparison.OrdinalIgnoreCase))
            ?? All.FirstOrDefault(o => o.Code.StartsWith(Current.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase))
            ?? All[0];

        /// <summary>
        /// Whether the interface is laid out right to left. Taken from the language actually
        /// shown (<see cref="CurrentOption"/>), not from Windows': on a Hebrew, Persian or Urdu
        /// Windows the app shows English, which must not be mirrored.
        /// </summary>
        public static bool RightToLeft { get; private set; }

        public static FlowDirection Flow => RightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        /// <summary>Picks the language (override, saved choice, then Windows) and applies it.</summary>
        public static void Apply()
        {
            string code = Environment.GetEnvironmentVariable(OverrideVariable);
            if (string.IsNullOrWhiteSpace(code))
                code = LoadSaved();

            CultureInfo culture = CultureInfo.CurrentUICulture;
            if (!string.IsNullOrWhiteSpace(code))
            {
                try
                {
                    culture = CultureInfo.GetCultureInfo(code.Trim());
                }
                catch (CultureNotFoundException)
                {
                }
            }

            Current = culture;
            RightToLeft = CultureInfo.GetCultureInfo(CurrentOption.Code).TextInfo.IsRightToLeft;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Properties.Resources.Culture = culture;
            UseWesternNumbers();
        }

        /// <summary>
        /// Numbers stay 0-9 with a dot whatever the language and Windows' region: Arabic-Indic
        /// digits and the Arabic decimal sign end up in the wrong order next to "MB" or a slot
        /// name, and sizes and versions have to read the same for everyone. Text is formatted
        /// with Western numbers (and the Gregorian calendar), and WPF draws digits as they are.
        /// </summary>
        static void UseWesternNumbers()
        {
            CultureInfo format = (CultureInfo)CultureInfo.CurrentCulture.Clone();
            format.NumberFormat = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
            if (!(format.DateTimeFormat.Calendar is GregorianCalendar))
                format.DateTimeFormat = (DateTimeFormatInfo)CultureInfo.InvariantCulture.DateTimeFormat.Clone();
            Thread.CurrentThread.CurrentCulture = format;
            CultureInfo.DefaultThreadCurrentCulture = format;

            if (westernDigits)
                return;
            westernDigits = true;
            // Set on each window as it appears; its pages, pop-ups and tool tips inherit it.
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((sender, args) =>
                NumberSubstitution.SetSubstitution((DependencyObject)sender, NumberSubstitutionMethod.European)));
        }

        static bool westernDigits;

        static string LoadSaved()
        {
            return Settings.Get("language");
        }

        /// <summary>Saves the choice for the next start. Returns false when it could not be written.</summary>
        public static bool Save(string code)
        {
            return Settings.Set("language", code);
        }
    }
}
