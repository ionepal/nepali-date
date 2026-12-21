// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The views of one day cell and one month/year chooser item. Each is one accessibility element (its own
// SemanticProperties.Description; the inner labels are hidden from screen readers) with a TapGestureRecognizer.
using System;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Shapes = Microsoft.Maui.Controls.Shapes;

namespace IoNepal.NepaliDate.Maui
{
    internal static class ViewKit
    {
        public static Label Text(double fontSize)
        {
            var l = new Label
            {
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.NoWrap,
                FontSize = fontSize,
                InputTransparent = true,
                Padding = new Thickness(0),
                Margin = new Thickness(0),
            };
            AutomationProperties.SetIsInAccessibleTree(l, false);
            return l;
        }

        public static void Font(Label l, ResolvedTheme t, double size)
        {
            l.FontFamily = t.FontFamily;   // null overrides an app-wide Label style font that may lack Devanagari
            l.FontSize = size;
        }

        public static void Font(Button b, ResolvedTheme t, double size)
        {
            b.FontFamily = t.FontFamily;
            b.FontSize = size;
        }

        public static Brush BrushOf(Color c) => new SolidColorBrush(c);
    }

    internal sealed class DayCellView : Grid
    {
        private readonly BoxView _band;
        private readonly Border _circle;
        private readonly VerticalStackLayout _stack;
        private readonly Label _day, _ad, _label;
        private readonly BoxView _dot;
        private double _cell = -1;

        public DayCellView(Action<DayCellView> tapped)
        {
            Padding = new Thickness(0);
            _band = new BoxView { VerticalOptions = LayoutOptions.Center, InputTransparent = true, IsVisible = false };
            _circle = new Border
            {
                StrokeShape = new Shapes.Ellipse(),
                StrokeThickness = 0,
                Padding = new Thickness(0),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true,
            };
            _day = ViewKit.Text(14);
            _ad = ViewKit.Text(9);
            _label = ViewKit.Text(8);
            _label.LineBreakMode = LineBreakMode.TailTruncation;
            _stack = new VerticalStackLayout
            {
                Spacing = 0,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true,
            };
            _stack.Add(_day);
            _stack.Add(_ad);
            _stack.Add(_label);
            _dot = new BoxView { WidthRequest = 5, HeightRequest = 5, CornerRadius = new CornerRadius(2.5), InputTransparent = true, IsVisible = false };
            AutomationProperties.SetIsInAccessibleTree(_band, false);
            AutomationProperties.SetIsInAccessibleTree(_circle, false);
            AutomationProperties.SetIsInAccessibleTree(_stack, false);
            AutomationProperties.SetIsInAccessibleTree(_dot, false);
            Add(_band);
            Add(_circle);
            Add(_stack);
            Add(_dot);
            AutomationProperties.SetIsInAccessibleTree(this, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (s, e) => tapped(this);
            GestureRecognizers.Add(tap);
        }

        public NepaliDate? Date { get; private set; }
        public bool CanPick { get; private set; }

        public void Update(DayCellModel m, ResolvedTheme t)
        {
            Date = m.Date;
            CanPick = m.Visible && m.Enabled;
            double cell = t.CellSize;
            if (cell != _cell)
            {
                _cell = cell;
                WidthRequest = cell;
                HeightRequest = cell;
                double d = Metrics.Circle(cell);
                _circle.WidthRequest = d;
                _circle.HeightRequest = d;
                _band.HeightRequest = d;
                _label.MaximumWidthRequest = cell - 2;
            }
            if (!m.Visible)
            {
                _band.IsVisible = false;
                _circle.IsVisible = false;
                _stack.IsVisible = false;
                _dot.IsVisible = false;
                SemanticProperties.SetDescription(this, "");
                AutomationProperties.SetIsInAccessibleTree(this, false);
                return;
            }
            AutomationProperties.SetIsInAccessibleTree(this, true);
            SemanticProperties.SetDescription(this, m.Description);
            var deco = m.Decoration as NepaliDayDecoration;

            // range band
            _band.IsVisible = m.Band != CellBand.None;
            if (_band.IsVisible)
            {
                _band.Color = t.Range;
                _band.HorizontalOptions = m.Band == CellBand.RightHalf ? LayoutOptions.End : m.Band == CellBand.LeftHalf ? LayoutOptions.Start : LayoutOptions.Fill;
                _band.WidthRequest = m.Band == CellBand.Full ? -1 : cell / 2;
            }

            // circle: selected fill, decoration background, today ring
            Color? fill = m.Filled ? t.Primary : (m.UseDecorationColors ? deco?.BackgroundColor : null);
            _circle.IsVisible = fill != null || m.TodayRing;
            _circle.Background = fill != null ? ViewKit.BrushOf(fill) : t.TransparentBrush;
            _circle.Stroke = m.TodayRing ? t.TodayBrush : t.TransparentBrush;
            _circle.StrokeThickness = m.TodayRing ? 2 : 0;

            // texts
            _stack.IsVisible = true;
            _stack.Opacity = m.Opacity;
            _day.Text = m.Label;
            _day.TextColor = m.UseDecorationColors && deco?.TextColor != null ? deco.TextColor : t.ColorOf(m.TextRole);
            _day.TextDecorations = m.Strikethrough ? TextDecorations.Strikethrough : TextDecorations.None;
            _day.FontAttributes = m.Filled || m.TodayRing ? FontAttributes.Bold : FontAttributes.None;
            ViewKit.Font(_day, t, t.FontSize);
            _ad.IsVisible = m.AdLabel.Length > 0;
            if (_ad.IsVisible)
            {
                _ad.Text = m.AdLabel;
                _ad.TextColor = t.ColorOf(m.AdTextRole);
                _ad.Opacity = m.Filled ? 0.85 : 1;
                ViewKit.Font(_ad, t, Metrics.AdFont(t.FontSize));
            }
            _label.IsVisible = m.DecorationLabel.Length > 0;
            if (_label.IsVisible)
            {
                _label.Text = m.DecorationLabel;
                _label.TextColor = m.Filled ? t.OnPrimary : (deco?.DotColor ?? t.Weekend);
                ViewKit.Font(_label, t, Metrics.LabelFont(t.FontSize));
            }

            // dot: under the number, or in the top-right corner when the cell has more text
            _dot.IsVisible = m.HasDot && deco?.DotColor != null;
            if (_dot.IsVisible)
            {
                _dot.Color = m.Filled ? t.OnPrimary : deco!.DotColor!;
                bool corner = _ad.IsVisible || _label.IsVisible;
                _dot.HorizontalOptions = corner ? LayoutOptions.End : LayoutOptions.Center;
                _dot.VerticalOptions = corner ? LayoutOptions.Start : LayoutOptions.End;
                _dot.Margin = corner ? new Thickness(0, cell * 0.09, cell * 0.16, 0) : new Thickness(0, 0, 0, cell * 0.1);
            }
        }
    }

    internal sealed class ChooserItemView : Border
    {
        private readonly Label _text;

        public ChooserItemView(Action<ChooserItemView> tapped)
        {
            _text = ViewKit.Text(14);
            Content = _text;
            Padding = new Thickness(2);
            StrokeThickness = 0;
            AutomationProperties.SetIsInAccessibleTree(this, true);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (s, e) => tapped(this);
            GestureRecognizers.Add(tap);
        }

        public int Value { get; private set; }
        public bool CanPick { get; private set; }

        public void Update(ChooserItemModel m, ResolvedTheme t)
        {
            Value = m.Value;
            CanPick = m.Enabled;
            StrokeShape = new Shapes.RoundRectangle { CornerRadius = new CornerRadius(t.CornerRadius * 0.67) };
            Background = m.Selected ? t.PrimaryBrush : t.TransparentBrush;
            Stroke = m.Current && !m.Selected ? t.BorderBrush : t.TransparentBrush;
            StrokeThickness = m.Current && !m.Selected ? 1 : 0;
            _text.Text = m.Label;
            _text.TextColor = t.ColorOf(m.TextRole);
            _text.FontAttributes = m.Selected || m.Current ? FontAttributes.Bold : FontAttributes.None;
            ViewKit.Font(_text, t, t.FontSize);
            SemanticProperties.SetDescription(this, m.Description);
            MinimumHeightRequest = Math.Min(44, t.CellSize);
        }
    }
}
