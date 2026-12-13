using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace FastbootEnhance
{
    /// <summary>
    /// Slide to Confirm, for the riskiest steps (erasing persist and the like): the knob is
    /// dragged to the end side; at 85% it locks and <see cref="Confirmed"/> fires once. Let go
    /// before that and it springs back. Keys: the end-side arrow moves it a quarter, Enter,
    /// Space or End confirm, Home or Escape return it. Works in RTL: positions are read in the
    /// control's own (mirrored) coordinates, so the drag follows FlowDirection.
    /// </summary>
    public partial class SlideToConfirm : UserControl
    {
        const double Commit = 0.85;
        const double KnobBox = 56; // knob 48 + track padding 4 on each side

        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
            "Progress", typeof(double), typeof(SlideToConfirm),
            new PropertyMetadata(0.0, (d, e) => ((SlideToConfirm)d).paint()));

        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            "Label", typeof(string), typeof(SlideToConfirm),
            new PropertyMetadata("", (d, e) => ((SlideToConfirm)d).setLabel((string)e.NewValue)));

        /// <summary>0 at rest, 1 at the end. Animatable.</summary>
        public double Progress
        {
            get => (double)GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public string Label
        {
            get => (string)GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        public bool IsDone { get; private set; }

        /// <summary>Raised once, when the knob locks at the end.</summary>
        public event EventHandler Confirmed;

        bool dragging;
        double startX, startProgress;

        public SlideToConfirm()
        {
            InitializeComponent();
            knob.MouseLeftButtonDown += onDown;
            knob.MouseMove += onMove;
            knob.MouseLeftButtonUp += onUp;
            knob.LostMouseCapture += delegate { if (dragging) release(); };
            SizeChanged += delegate { paint(); };
            GotKeyboardFocus += delegate { focus_ring.Visibility = Visibility.Visible; };
            LostKeyboardFocus += delegate { focus_ring.Visibility = Visibility.Collapsed; };
            IsEnabledChanged += delegate { Opacity = IsEnabled ? 1 : 0.45; Cursor = IsEnabled ? Cursors.Hand : Cursors.Arrow; };
            AutomationProperties.SetHelpText(this, Properties.Resources.slide_confirm_help);
        }

        double travel => Math.Max(1, ActualWidth - KnobBox);

        void setLabel(string text)
        {
            label.Text = text ?? "";
            AutomationProperties.SetName(this, label.Text);
        }

        void paint()
        {
            double p = Math.Max(0, Math.Min(1, Progress));
            double x = p * travel;
            knob_shift.X = x;
            fill.Width = IsDone ? ActualWidth : x + KnobBox;
            label.Opacity = Math.Max(0, 1 - p * 1.6);
        }

        void onDown(object sender, MouseButtonEventArgs e)
        {
            if (IsDone || !IsEnabled)
                return;
            Focus();
            BeginAnimation(ProgressProperty, null);
            dragging = true;
            startX = e.GetPosition(this).X;
            startProgress = Progress;
            knob.CaptureMouse();
            press(true);
            e.Handled = true;
        }

        void onMove(object sender, MouseEventArgs e)
        {
            if (!dragging)
                return;
            double p = startProgress + (e.GetPosition(this).X - startX) / travel;
            p = Math.Max(0, Math.Min(1, p));
            if (p >= Commit)
            {
                dragging = false;
                knob.ReleaseMouseCapture();
                confirm();
                return;
            }
            Progress = p;
        }

        void onUp(object sender, MouseButtonEventArgs e)
        {
            if (!dragging)
                return;
            knob.ReleaseMouseCapture();
            release();
        }

        void release()
        {
            dragging = false;
            press(false);
            if (!IsDone)
                animateTo(0, 420, new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 1, Springiness = 6 });
        }

        void confirm()
        {
            if (IsDone)
                return;
            IsDone = true;
            press(false);
            fill.Opacity = 1;
            animateTo(1, 200, new CubicEase { EasingMode = EasingMode.EaseOut });
            label.Opacity = 0;
            Confirmed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Back to the start, ready again.</summary>
        public void Reset()
        {
            IsDone = false;
            fill.Opacity = 0.35;
            animateTo(0, 320, new CubicEase { EasingMode = EasingMode.EaseOut });
        }

        void animateTo(double to, int ms, IEasingFunction ease)
        {
            if (!SystemParameters.ClientAreaAnimation)
            {
                BeginAnimation(ProgressProperty, null);
                Progress = to;
                return;
            }
            DoubleAnimation move = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease };
            move.Completed += delegate
            {
                // Keep the end value as a local value, so the next drag starts from it.
                BeginAnimation(ProgressProperty, null);
                Progress = to;
            };
            BeginAnimation(ProgressProperty, move);
        }

        void press(bool down)
        {
            double to = down ? 0.97 : 1;
            DoubleAnimation squeeze = new DoubleAnimation(to, TimeSpan.FromMilliseconds(down ? 90 : 260))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = down ? 0 : 0.5 },
            };
            knob_scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, squeeze);
            knob_scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, squeeze);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (IsDone || !IsEnabled)
                return;
            bool rtl = FlowDirection == FlowDirection.RightToLeft;
            Key forward = rtl ? Key.Left : Key.Right, back = rtl ? Key.Right : Key.Left;
            double p = Progress;
            if (e.Key == forward)
                p += 0.25;
            else if (e.Key == back)
                p -= 0.25;
            // Intentional: Enter, Space and End complete the slide, as pressing the old focused
            // button did. The control is disabled until the typed word matches, so the keyboard
            // passes the same guards as a drag.
            else if (e.Key == Key.Enter || e.Key == Key.Space || e.Key == Key.End)
                p = 1;
            else if (e.Key == Key.Home || e.Key == Key.Escape && p > 0)
                p = 0;
            else
                return;
            e.Handled = true;
            p = Math.Max(0, Math.Min(1, p));
            if (p >= Commit)
                confirm();
            else
                animateTo(p, 200, new CubicEase { EasingMode = EasingMode.EaseOut });
        }

        /// <summary>
        /// Screen readers and UI automation see a button they can invoke. Invoking passes the
        /// same guards as the keyboard and a drag: nothing happens while the control is disabled
        /// (the typed word does not match yet) or already done.
        /// </summary>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new SlidePeer(this);
        }

        void invokeFromAutomation()
        {
            if (IsDone || !IsEnabled)
                return;
            confirm();
        }

        sealed class SlidePeer : UserControlAutomationPeer, IInvokeProvider
        {
            public SlidePeer(SlideToConfirm owner) : base(owner)
            {
            }

            protected override AutomationControlType GetAutomationControlTypeCore()
            {
                return AutomationControlType.Button;
            }

            protected override string GetClassNameCore()
            {
                return nameof(SlideToConfirm);
            }

            public override object GetPattern(PatternInterface patternInterface)
            {
                return patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);
            }

            void IInvokeProvider.Invoke()
            {
                if (!IsEnabled())
                    throw new ElementNotEnabledException();
                SlideToConfirm slide = (SlideToConfirm)Owner;
                slide.Dispatcher.BeginInvoke(new Action(slide.invokeFromAutomation));
            }
        }
    }
}
