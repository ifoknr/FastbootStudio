using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FastbootEnhance
{
    /// <summary>
    /// Liquid Dial, the flash screen's timer: a 270 degree arc ruler (ticks) that fills with
    /// mint as <see cref="Value"/> goes from 0 to <see cref="Maximum"/>. The fill eases to each
    /// new value. The time and the label sit on top of it in XAML. Always drawn left to right,
    /// like a clock face, whatever the language.
    /// </summary>
    public class LiquidDial : FrameworkElement
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "Value", typeof(double), typeof(LiquidDial),
            new PropertyMetadata(0.0, (d, e) => ((LiquidDial)d).glide()));

        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            "Maximum", typeof(double), typeof(LiquidDial),
            new PropertyMetadata(100.0, (d, e) => ((LiquidDial)d).glide()));

        static readonly DependencyProperty ShownProperty = DependencyProperty.Register(
            "Shown", typeof(double), typeof(LiquidDial),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
            "TrackBrush", typeof(Brush), typeof(LiquidDial),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty FillBrushProperty = DependencyProperty.Register(
            "FillBrush", typeof(Brush), typeof(LiquidDial),
            new FrameworkPropertyMetadata(Brushes.Aquamarine, FrameworkPropertyMetadataOptions.AffectsRender));

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public Brush TrackBrush
        {
            get => (Brush)GetValue(TrackBrushProperty);
            set => SetValue(TrackBrushProperty, value);
        }

        public Brush FillBrush
        {
            get => (Brush)GetValue(FillBrushProperty);
            set => SetValue(FillBrushProperty, value);
        }

        const double Sweep = 270;
        const double Start = 135; // degrees, clockwise from the right: the arc opens at the bottom
        const int Ticks = 40;

        public LiquidDial()
        {
            FlowDirection = FlowDirection.LeftToRight;
        }

        void glide()
        {
            double target = Maximum <= 0 ? 0 : Math.Max(0, Math.Min(1, Value / Maximum));
            if (!SystemParameters.ClientAreaAnimation)
            {
                BeginAnimation(ShownProperty, null);
                SetValue(ShownProperty, target);
                return;
            }
            BeginAnimation(ShownProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(600))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            });
        }

        protected override Size MeasureOverride(Size available)
        {
            double side = double.IsInfinity(available.Width) ? 134 : Math.Min(available.Width, double.IsInfinity(available.Height) ? available.Width : available.Height);
            return new Size(side, side);
        }

        protected override void OnRender(DrawingContext dc)
        {
            double side = Math.Min(ActualWidth, ActualHeight);
            if (side <= 0)
                return;
            Point c = new Point(ActualWidth / 2, ActualHeight / 2);
            double outer = side / 2 - 2, inner = outer - 10, band = outer - 5;
            double shown = (double)GetValue(ShownProperty);

            // The ruler: thin ticks along the arc.
            Pen tick = new Pen(TrackBrush, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            tick.Freeze();
            for (int i = 0; i <= Ticks; i++)
            {
                double a = (Start + Sweep * i / Ticks) * Math.PI / 180;
                double r0 = i % 5 == 0 ? inner - 3 : inner;
                dc.DrawLine(tick, at(c, r0, a), at(c, outer, a));
            }

            // The liquid: a thick mint band over the ruler, as far as the value.
            if (shown > 0.001)
            {
                double end = Start + Sweep * shown;
                StreamGeometry arc = new StreamGeometry();
                using (StreamGeometryContext g = arc.Open())
                {
                    g.BeginFigure(at(c, band, Start * Math.PI / 180), false, false);
                    g.ArcTo(at(c, band, end * Math.PI / 180), new Size(band, band), 0, Sweep * shown > 180,
                        SweepDirection.Clockwise, true, false);
                }
                arc.Freeze();
                Pen liquid = new Pen(FillBrush, 10) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                liquid.Freeze();
                dc.DrawGeometry(null, liquid, arc);
            }
        }

        static Point at(Point c, double r, double a) => new Point(c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a));
    }
}
