using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace FastbootEnhance
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static MainWindow THIS;
        internal const string version = "3.2.0";

        /// <summary>"v3.2.0", for the rail and About.</summary>
        public static string versionLabel => "v" + version + (isTestBuild ? " · " + Properties.Resources.version_test_build : "");

        /// <summary>A version with a dash ("3.1.0-beta.1") is a test build, and is shown as one.</summary>
        public static bool isTestBuild => version.IndexOf('-') >= 0;

        public MainWindow()
        {
            InitializeComponent();
            THIS = this;
            FlowDirection = Languages.Flow;
            ThemedWindow.Attach(this);
            // The background polls slow down while the app is not in front.
            Pace.Attach(this);
            // Back where it was last time: monitor, position, size, maximised.
            WindowPlace.Attach(this);

            clearStagingDirectories();

            PayloadUI.init();
            FastbootUI.init();
            BackupUI.init();
            ImageToolsUI.init();
            SuperUI.init();
            SamsungUI.init();

            Title += " v" + version;

            // "FastbootStudio.exe ota.zip", or a package dropped onto the exe, opens it straight away.
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && File.Exists(args[1]))
            {
                string path = args[1];
                Loaded += delegate
                {
                    // A payload or an OTA zip goes to the Payload Dumper; any other image to Image Tools.
                    if (looksLikePayload(path))
                    {
                        PayloadUI.openFromPath(path);
                    }
                    else
                    {
                        main_tabs.SelectedItem = images_tab;
                        ImageToolsUI.openFromPath(path);
                    }
                };
            }

            // The rows' tick boxes, from the keyboard: Space.
            Helper.toggleOnSpace(backup_partition_list);
            Helper.toggleOnSpace(images_partitions);
            Helper.toggleOnSpace(samsung_entries);

            Motion.AttachNav(main_tabs);
            wireQuickAction();
            wireLogs();
            wireLanguages();
            wireThemes();
            wireRendering();
            wireTextSize();
            wireDensity();
            wireDrivers();
            UpdateUI.init();
            RootUI.init();
            PhoneUI.init();
            TerminalUI.init();
            HelpUI.init();
            WelcomeUI.init();

            // Esc closes the tour or the help panel, whichever is on top; then the shortcuts.
            PreviewKeyDown += (sender, e) =>
            {
                // Not under the tour or What's new: they cover the pages the shortcuts act on.
                if (!WelcomeUI.HandleKey(e) && !HelpUI.HandleKey(e) && !WelcomeUI.IsOpen)
                    handleShortcut(e);
            };

            backdrop.IsChecked = DarkTitleBar.BackdropWanted;
            backdrop.IsEnabled = DarkTitleBar.BackdropAvailable && Rendering.Chosen == Rendering.Mode.Gpu;
            backdrop.Click += delegate
            {
                Settings.Set(DarkTitleBar.BackdropKey, backdrop.IsChecked == true ? "on" : "off");
                DarkTitleBar.Apply(this);
            };

            // Closing mid-flash kills the worker between partitions and can leave the phone
            // half written, so it has to be a deliberate choice.
            Closing += delegate (object sender, System.ComponentModel.CancelEventArgs e)
            {
                string question = closeQuestion();
                if (question == null)
                    return;

                if (ThemedDialog.Show(question, Properties.Resources.confirm_title,
                        MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                    e.Cancel = true;
            };

            Closed += delegate
            {
                // A payload flash is stopped; a single fastboot command (a flash, an erase) is left
                // to finish on its own, as the question said: cutting one write is the worse end.
                FastbootUI.abortFlash();
                BackupUI.shutdown();
                ImageToolsUI.shutdown();
                SuperUI.shutdown();
                SamsungUI.shutdown();
                TerminalUI.shutdown();
                PayloadUI.cancelRunningWork();
                PayloadUI.closeCurrent();
                clearStagingDirectories();
            };
        }

        /// <summary>
        /// What closing now would interrupt, as a question; null when nothing is running. Every
        /// page reports its jobs to <see cref="Busy"/>, so a Terminal command, a backup and the
        /// Root page are asked about too, and each question says what closing really does.
        /// </summary>
        static string closeQuestion()
        {
            if (Busy.Is(Busy.Job.Flash))
            {
                string step = FastbootUI.runningStep;
                return FastbootUI.flashingPayload || step == null ? Properties.Resources.confirm_close_flashing
                    : string.Format(Properties.Resources.confirm_close_fastboot, Helper.ltr(shortCommand("fastboot " + step)));
            }
            if (Busy.Is(Busy.Job.RootFlash) || Busy.Is(Busy.Job.Root))
                return Properties.Resources.confirm_close_root;
            if (Busy.Is(Busy.Job.TerminalFastboot))
                return string.Format(Properties.Resources.confirm_close_fastboot, Helper.ltr(shortCommand(TerminalUI.runningLine)));
            if (Busy.Is(Busy.Job.TerminalAdb))
                return string.Format(Properties.Resources.confirm_close_terminal, Helper.ltr(shortCommand(TerminalUI.runningLine)));
            if (Busy.Is(Busy.Job.Backup))
                return Properties.Resources.confirm_close_backup;
            if (Busy.Is(Busy.Job.BackupFastboot))
                return string.Format(Properties.Resources.confirm_close_fastboot, Busy.Name(Busy.Job.BackupFastboot));
            if (!Busy.Any)
                return null;
            // The Payload Dumper alone says what it is doing; the other pages (Super, Samsung,
            // Image Tools) are named, so the question is not a guess.
            if (Busy.Is(Busy.Job.Payload) && Busy.Names == Busy.Name(Busy.Job.Payload))
                return Properties.Resources.confirm_close_extracting;
            return string.Format(Properties.Resources.confirm_close_page, Busy.Names);
        }

        static string shortCommand(string command)
        {
            command = command ?? "";
            return command.Length > 60 ? command.Substring(0, 57) + "…" : command;
        }

        /// <summary>One button per language; the one in use is highlighted.</summary>
        void wireLanguages()
        {
            Languages.Option current = Languages.CurrentOption;
            foreach (Languages.Option option in Languages.Offered.Concat(new[] { current }).Distinct())
            {
                Languages.Option choice = option;
                System.Windows.Controls.Button button = new System.Windows.Controls.Button
                {
                    Content = choice.NativeName,
                    Tag = choice.Code,
                    Padding = new Thickness(14, 5, 14, 5),
                    Margin = new Thickness(0, 0, 8, 8),
                    Style = (Style)FindResource(choice == current ? "AccentButton" : "GhostButton"),
                };
                button.Click += delegate
                {
                    if (choice == Languages.CurrentOption)
                        return;
                    if (Busy.Any)
                    {
                        ThemedDialog.Show(string.Format(Properties.Resources.busy_wait, Busy.Names));
                        return;
                    }
                    Languages.Save(choice.Code);
                    if (ThemedDialog.Show(Properties.Resources.language_restart, choice.NativeName,
                            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes) == MessageBoxResult.Yes)
                        App.Restart();
                };
                language_buttons.Children.Add(button);
            }
        }

        /// <summary>Dark, light, or as Windows: the one chosen is highlighted. Applies on restart.</summary>
        void wireThemes()
        {
            Theme.Mode[] modes = { Theme.Mode.Dark, Theme.Mode.Light, Theme.Mode.System };
            string[] names = { Properties.Resources.theme_dark, Properties.Resources.theme_light, Properties.Resources.theme_system };
            for (int i = 0; i < modes.Length; i++)
            {
                Theme.Mode mode = modes[i];
                System.Windows.Controls.Button button = new System.Windows.Controls.Button
                {
                    Content = names[i],
                    Tag = mode.ToString().ToLowerInvariant(),
                    Style = (Style)FindResource(mode == Theme.Chosen ? "SegmentOn" : "SegmentOff"),
                };
                button.Click += delegate
                {
                    if (mode == Theme.Chosen)
                        return;
                    if (Busy.Any)
                    {
                        ThemedDialog.Show(string.Format(Properties.Resources.busy_wait, Busy.Names));
                        return;
                    }
                    Theme.Save(mode);
                    if (ThemedDialog.Show(Properties.Resources.theme_restart, Properties.Resources.theme,
                            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes) == MessageBoxResult.Yes)
                        App.Restart();
                };
                theme_buttons.Children.Add(button);
            }
        }

        /// <summary>
        /// The device bar's Quick action: a menu of the three things most often started from
        /// any page. Each one goes to its page and presses that page's own button, so the
        /// page's checks and flow are the same as when it is used directly.
        /// </summary>
        void wireQuickAction()
        {
            bar_quick.Click += delegate
            {
                bar_quick.ContextMenu.PlacementTarget = bar_quick;
                bar_quick.ContextMenu.IsOpen = true;
            };
            bar_quick_image.Click += delegate { pressOn(images_tab, images_open); };
            bar_quick_backup.Click += delegate { main_tabs.SelectedItem = backup_tab; };
            bar_quick_payload.Click += delegate { pressOn(payload_tab, payload_load_btn); };
        }

        /// <remarks>
        /// Only for buttons that open a file picker or a page. Never pass a button that writes to,
        /// erases or reboots the device: a quick action must never be a shortcut past a check.
        /// </remarks>
        void pressOn(System.Windows.Controls.TabItem tab, System.Windows.Controls.Button button)
        {
            main_tabs.SelectedItem = tab;
            // After the page has been laid out, so the button's visibility is known.
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (button.IsEnabled && button.IsVisible)
                    button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        /// <summary>Software or graphics card drawing: the one in use is highlighted. Applies on restart.</summary>
        void wireRendering()
        {
            Rendering.Mode[] modes = { Rendering.Mode.Software, Rendering.Mode.Gpu };
            string[] names = { Properties.Resources.rendering_software, Properties.Resources.rendering_gpu };
            for (int i = 0; i < modes.Length; i++)
            {
                Rendering.Mode mode = modes[i];
                System.Windows.Controls.Button button = new System.Windows.Controls.Button
                {
                    Content = names[i],
                    Tag = mode.ToString().ToLowerInvariant(),
                    Style = (Style)FindResource(mode == Rendering.Chosen ? "SegmentOn" : "SegmentOff"),
                };
                button.Click += delegate
                {
                    if (mode == Rendering.Chosen)
                        return;
                    if (Busy.Any)
                    {
                        ThemedDialog.Show(string.Format(Properties.Resources.busy_wait, Busy.Names));
                        return;
                    }
                    Rendering.Save(mode);
                    if (ThemedDialog.Show(Properties.Resources.rendering_restart, Properties.Resources.rendering,
                            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.Yes) == MessageBoxResult.Yes)
                        App.Restart();
                };
                rendering_buttons.Children.Add(button);
            }
        }

        /// <summary>Settings → USB drivers: whether Google's and Samsung's are installed, and their install windows.</summary>
        void wireDrivers()
        {
            settings_google_driver.Click += delegate { DriverUI.InstallGoogle(showDrivers); };
            settings_samsung_driver.Click += delegate { DriverUI.InstallSamsung(showDrivers); };
            // Read again each time Settings opens: a driver may have been added since.
            main_tabs.SelectionChanged += (sender, e) =>
            {
                if (e.OriginalSource == main_tabs && main_tabs.SelectedItem == settings_tab)
                    showDrivers();
            };
            showDrivers();
        }

        void showDrivers()
        {
            bool google = false, samsung = false;
            Helper.offloadAndRun(new Action(delegate
            {
                google = DriverUI.GoogleInstalled();
                samsung = DriverUI.SamsungInstalled();
            }), new Action(delegate
            {
                settings_google_driver_status.Text = google ? Properties.Resources.driver_google_ok : Properties.Resources.driver_google_missing;
                settings_samsung_driver_status.Text = samsung ? Properties.Resources.samsung_driver_ok : Properties.Resources.samsung_driver_missing;
                settings_google_driver_dot.Fill = Palette.Get(google ? "Ok" : "Danger");
                settings_samsung_driver_dot.Fill = Palette.Get(samsung ? "Ok" : "Danger");
                settings_google_driver.Visibility = google ? Visibility.Collapsed : Visibility.Visible;
                settings_samsung_driver.Visibility = samsung ? Visibility.Collapsed : Visibility.Visible;
            }));
        }

        /// <summary>Small, default, large, larger: applies to every page right away.</summary>
        void wireTextSize()
        {
            TextSize.Apply(root_grid);
            string[] names = { Properties.Resources.text_size_small, Properties.Resources.text_size_default,
                Properties.Resources.text_size_large, Properties.Resources.text_size_larger };
            for (int i = 0; i < TextSize.Codes.Length; i++)
            {
                string code = TextSize.Codes[i];
                System.Windows.Controls.Button button = new System.Windows.Controls.Button
                {
                    Content = names[i],
                    Tag = code,
                };
                button.Click += delegate
                {
                    TextSize.Set(root_grid, code);
                    TextSize.Save(code);
                    paintTextSizes();
                };
                text_size_buttons.Children.Add(button);
            }
            paintTextSizes();

            // The hero's button checks right away and shows the answer where updates live.
            about_check_updates.Click += delegate
            {
                main_tabs.SelectedItem = settings_tab;
                update_check_now.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            };
        }

        /// <summary>
        /// Ctrl+O opens a file on the page that takes one, Ctrl+L the log, F1 this page's help,
        /// Ctrl+, the settings. Nothing fires while a text box has the keyboard, except F1.
        /// </summary>
        void handleShortcut(System.Windows.Input.KeyEventArgs e)
        {
            bool ctrl = (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) != 0;
            if (e.Key == System.Windows.Input.Key.F1)
            {
                HelpUI.Open(main_tabs.SelectedItem as System.Windows.Controls.TabItem);
                e.Handled = true;
                return;
            }
            // Ctrl+F: the find bar of this page's log, from anywhere on the page but another text field.
            if (ctrl && e.Key == System.Windows.Input.Key.F && findOnPage() != null
                && (!(System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox focused) || focused.IsReadOnly))
            {
                findOnPage().Open();
                e.Handled = true;
                return;
            }
            if (!ctrl || System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox)
                return;
            if (e.Key == System.Windows.Input.Key.L)
            {
                main_tabs.SelectedItem = logs_tab;
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.OemComma)
            {
                main_tabs.SelectedItem = settings_tab;
                e.Handled = true;
            }
            else if (e.Key == System.Windows.Input.Key.O)
            {
                System.Windows.Controls.Button open =
                    main_tabs.SelectedItem == payload_tab ? payload_load_btn
                    : main_tabs.SelectedItem == images_tab ? images_open
                    : main_tabs.SelectedItem == samsung_tab ? samsung_open
                    : main_tabs.SelectedItem == super_tab ? super_import
                    : main_tabs.SelectedItem == root_tab ? root_pick
                    : main_tabs.SelectedItem == flash_tab ? fastboot_flash_payload
                    : null;
                if (open != null && open.IsEnabled && open.IsVisible)
                {
                    open.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                    e.Handled = true;
                }
            }
        }

        void paintTextSizes()
        {
            foreach (System.Windows.Controls.Button button in text_size_buttons.Children)
                button.Style = (Style)FindResource((string)button.Tag == TextSize.Chosen ? "SegmentOn" : "SegmentOff");
        }

        static bool looksLikePayload(string path)
        {
            try
            {
                byte[] magic = new byte[4];
                using (FileStream file = File.OpenRead(path))
                {
                    if (file.Read(magic, 0, 4) < 4)
                        return true;
                }
                bool payload = magic[0] == 'C' && magic[1] == 'r' && magic[2] == 'A' && magic[3] == 'U';
                bool zip = magic[0] == 0x50 && magic[1] == 0x4B;
                return payload || zip;
            }
            catch (IOException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }

        const int MaxLogBoxChars = 400000;

        // Find (Ctrl+F) and the copy menu of each log box.
        LogFind logsFind, flashFind, terminalFind;

        /// <summary>The find bar of the page in view, or null on a page without a log.</summary>
        LogFind findOnPage()
        {
            return main_tabs.SelectedItem == logs_tab ? logsFind
                : main_tabs.SelectedItem == flash_tab ? flashFind
                : main_tabs.SelectedItem == terminal_tab ? terminalFind
                : null;
        }

        /// <summary>Comfortable or compact: applies to every page right away, like the text size.</summary>
        void wireDensity()
        {
            string[] names = { Properties.Resources.density_comfortable, Properties.Resources.density_compact };
            for (int i = 0; i < Density.Codes.Length; i++)
            {
                string code = Density.Codes[i];
                System.Windows.Controls.Button button = new System.Windows.Controls.Button
                {
                    Content = names[i],
                    Tag = code,
                };
                System.Windows.Automation.AutomationProperties.SetAutomationId(button, "density_" + code);
                button.Click += delegate
                {
                    Density.Set(Application.Current.Resources, code);
                    Density.Save(code);
                    paintDensity();
                };
                density_buttons.Children.Add(button);
            }
            paintDensity();
        }

        void paintDensity()
        {
            foreach (System.Windows.Controls.Button button in density_buttons.Children)
                button.Style = (Style)FindResource((string)button.Tag == Density.Chosen ? "SegmentOn" : "SegmentOff");
        }

        /// <summary>The Logs page shows the whole session; the Flash page shows the same feed.</summary>
        void wireLogs()
        {
            log_text.Text = LogStore.Snapshot();
            logsFind = LogFind.Attach(log_text, "logs");
            flashFind = LogFind.Attach(flash_log, "flash");
            terminalFind = LogFind.Attach(terminal_output, "terminal");
            log_find.Click += delegate { logsFind.Open(); };

            LogStore.LineAdded += line =>
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    appendTo(log_text, line);
                    if (FastbootUI.flashing)
                        appendTo(flash_log, line);
                }));
            };

            LogStore.Cleared += () => Dispatcher.BeginInvoke(new Action(delegate
            {
                log_text.Clear();
                forgetLength(log_text);
            }));

            log_clear.Click += delegate { LogStore.Clear(); };
            log_open_folder.Click += delegate
            {
                try
                {
                    Directory.CreateDirectory(LogStore.Folder);
                    Process.Start(new ProcessStartInfo("explorer.exe", FastbootEnhance.Core.Adb.AdbCommand.WindowsArgument(LogStore.Folder))
                    {
                        UseShellExecute = true
                    });
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.ComponentModel.Win32Exception)
                {
                    ThemedDialog.Show(e.Message, Properties.Resources.error, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            root_probe.IsChecked = AdbFacts.RootProbe;
            root_probe.Click += delegate
            {
                Settings.Set(AdbFacts.RootProbeKey, root_probe.IsChecked == true ? "on" : "off");
            };
            log_copy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(LogStore.Snapshot());
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    // Another app is holding the clipboard; nothing useful to do about it.
                }
            };
        }

        /// <summary>
        /// The length of each log box's text. Reading TextBox.Text copies the whole document,
        /// so the length is tracked here instead of being read on every line.
        /// </summary>
        static readonly System.Collections.Generic.Dictionary<System.Windows.Controls.TextBox, int> logLengths =
            new System.Collections.Generic.Dictionary<System.Windows.Controls.TextBox, int>();

        /// <summary>Call after clearing a log box.</summary>
        public static void forgetLength(System.Windows.Controls.TextBox box)
        {
            logLengths.Remove(box);
        }

        /// <summary>Appends a line, keeping the box bounded.</summary>
        static void appendTo(System.Windows.Controls.TextBox box, string line)
        {
            int known;
            int length = logLengths.TryGetValue(box, out known) ? known : box.Text.Length;
            if (length > MaxLogBoxChars)
            {
                // Measured again here: the box may have been cleared since the length was stored.
                string text = box.Text;
                string kept = text.Length > MaxLogBoxChars / 2 ? text.Substring(text.Length - MaxLogBoxChars / 2) : text;
                box.Text = kept;
                length = kept.Length;
            }
            box.AppendText(line + "\n");
            logLengths[box] = length + line.Length + 1;
            box.ScrollToEnd();
        }

        /// <summary>
        /// Removes anything a previous run left behind. These directories only ever hold
        /// images on their way to the device, so they are safe to drop on start and on exit.
        /// </summary>
        static void clearStagingDirectories()
        {
            foreach (string path in new[] { PayloadUI.PAYLOAD_TMP, FastbootUI.PAYLOAD_TMP })
            {
                try
                {
                    if (Directory.Exists(path))
                        Directory.Delete(path, true);
                }
                catch (DirectoryNotFoundException)
                {
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }

        /// <summary>
        /// Opens a link in the user's browser. Modern .NET will not launch a URL unless the
        /// shell is asked to handle it, so UseShellExecute has to be set.
        /// </summary>
        static void openInBrowser(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception e)
            {
                ThemedDialog.Show(e.Message);
            }
        }

        private void Telegram_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://t.me/IFOKNR1");
        }

        private void Group_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://t.me/BeNeXTBrO");
        }

        private void Site_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://ifoknr.com");
        }

        private void GitHub_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://github.com/ifoknr");
        }

        /// <summary>The MIT licence of the original project, shipped inside the app.</summary>
        private void License_Click(object sender, RoutedEventArgs e)
        {
            string text;
            using (Stream stream = typeof(MainWindow).Assembly.GetManifestResourceStream("LICENSE.txt"))
            using (StreamReader reader = new StreamReader(stream))
                text = reader.ReadToEnd();
            ThemedDialog.Show(text.Trim(), Properties.Resources.about_license);
        }

        private void Thread_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://www.akr-developers.com/d/506");
        }

        private void OSS_Click(object sender, RoutedEventArgs e)
        {
            openInBrowser("https://github.com/libxzr/FastbootEnhance");
        }
    }
}
