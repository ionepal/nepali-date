// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Tests of the WPF controls on an STA thread: dependency properties, keys, routed events, UI Automation names,
// themes, and rendering to PNGs with RenderTargetBitmap (no window is shown).
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Wpf;

namespace PickerTests
{
    internal static class WpfTests
    {
        private static NepaliDate D(int y, int m, int d) => NepaliDate.Of(y, m, d);

        public static void Run()
        {
            T.Run("wpf calendar", Calendar);
            T.Run("wpf picker", Picker);
            T.Run("wpf render", Render);
            Console.WriteLine("wpf done");
        }

        private static void Layout(FrameworkElement e)
        {
            // An element created in code gets its theme style (and template) once it has a parent, as in a window.
            FrameworkElement root = e;
            if (e.Parent == null && VisualTreeHelper.GetParent(e) == null) root = new Border { Child = e };
            while (root.Parent is FrameworkElement up) root = up;
            root.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            root.Arrange(new Rect(root.DesiredSize));
            root.UpdateLayout();
        }

        private static IEnumerable<TElem> Find<TElem>(DependencyObject root) where TElem : DependencyObject
        {
            int n = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < n; i++)
            {
                var c = VisualTreeHelper.GetChild(root, i);
                if (c is TElem t) yield return t;
                foreach (var x in Find<TElem>(c)) yield return x;
            }
        }

        private static void Calendar()
        {
            var cal = new NepaliCalendar { TodayDate = D(2082, 1, 10) };
            int changed = 0, months = 0;
            NepaliDate? last = null;
            cal.ValueChanged += (s, e) => { changed++; last = e.NewValue; };
            cal.MonthChanged += (s, e) => months++;
            cal.Value = D(2082, 1, 15);
            T.Check("wpf value", cal.DisplayMonth == 1 && changed == 1 && last == D(2082, 1, 15));
            T.Eq("wpf ValueAd follows", (DateTime?)new DateTime(2025, 4, 28), cal.ValueAd);
            T.Eq("wpf title ne", "वैशाख २०८२", cal.Title);
            T.Check("wpf key Down", cal.HandleKey(Key.Down, ModifierKeys.None) && cal.FocusedDate == D(2082, 1, 22));
            T.Check("wpf key Shift+PageDown", cal.HandleKey(Key.PageDown, ModifierKeys.Shift) && cal.DisplayYear == 2083);
            T.Check("wpf key Enter", cal.HandleKey(Key.Enter, ModifierKeys.None) && cal.Value == D(2083, 1, 22) && changed == 2);
            T.Check("wpf MonthChanged", months >= 2);
            cal.ValueAd = new DateTime(2025, 4, 14);
            T.Eq("wpf set ValueAd", (NepaliDate?)D(2082, 1, 1), cal.Value);
            cal.LanguageCode = "en";
            T.Eq("wpf title en", "Baisakh 2082", cal.Title);
            T.Eq("wpf day 1 accessible name", "Monday, 1 Baisakh 2082, selected", cal.Days[1].AccessibleName);
            cal.FirstDayOfWeek = 1;
            T.Eq("wpf fdw=1 first cell", (NepaliDate?)D(2082, 1, 1), cal.Days[0].Date);
            T.Eq("wpf weekday header", "Mon", cal.Weekdays[0].ShortName);
            cal.MinDate = D(2082, 1, 1);
            T.Check("wpf min stops previous", !cal.PreviousMonth());
            cal.IsDateDisabled = d => d.Day == 3;
            T.Check("wpf disabled day", !cal.SelectDate(D(2082, 1, 3)) && cal.Days[2].IsDisabled);
            cal.Mode = NepaliPickerMode.Range;
            int rc = 0;
            cal.RangeChanged += (s, e) => rc++;
            cal.SelectDate(D(2082, 1, 9));
            cal.SelectDate(D(2082, 1, 4));
            T.Check("wpf range", cal.SelectedRangeStart == D(2082, 1, 4) && cal.SelectedRangeEnd == D(2082, 1, 9) && rc == 2);
            T.Check("wpf range band flags", cal.Days[3].IsRangeStartBand && cal.Days[5].IsInRangeMiddle && cal.Days[8].IsRangeEndBand);
            cal.ShowAdDates = true;
            T.Eq("wpf AD title", "Apr–May 2025", cal.AdTitle);
            T.Eq("wpf AD label", "14", cal.Days[0].AdLabel);

            // UI Automation names of the day buttons
            Layout(cal);
            string? name = null;
            foreach (var b in Find<NepaliCalendarDayButton>(cal))
            {
                var peer = UIElementAutomationPeer.CreatePeerForElement(b);
                string n = peer.GetName();
                if (n.StartsWith("Monday, 1 Baisakh 2082")) { name = n; break; }
            }
            T.Check("wpf UIA day name", name != null && name.StartsWith("Monday, 1 Baisakh 2082"), name);
            var calPeer = UIElementAutomationPeer.CreatePeerForElement(cal);
            T.Eq("wpf UIA calendar type", AutomationControlType.Calendar, calPeer.GetAutomationControlType());
            T.Check("wpf template days", cal.Days.Count == 42 && cal.Weekdays.Count == 7);
        }

        private static void Picker()
        {
            var p = new NepaliDatePicker { LanguageCode = "en", Width = 240 };
            Layout(p);
            T.Check("wpf picker template parts", p.Calendar != null);
            int changed = 0;
            p.ValueChanged += (s, e) => changed++;
            p.Value = D(2082, 1, 15);
            T.Eq("wpf picker text", "15 Baisakh 2082", p.Text);
            T.Eq("wpf picker popup calendar value", (NepaliDate?)D(2082, 1, 15), p.Calendar!.Value);
            p.Text = "२०८२-०३-०७";
            T.Check("wpf picker Enter commits", p.HandleKey(Key.Enter, ModifierKeys.None) && p.Value == D(2082, 3, 7) && p.Text == "7 Asar 2082");
            p.Text = "nonsense";
            T.Check("wpf picker invalid", !p.CommitText() && p.HasInputError && p.Value == D(2082, 3, 7));
            T.Check("wpf picker Escape undoes", p.HandleKey(Key.Escape, ModifierKeys.None) && !p.HasInputError && p.Text == "7 Asar 2082");
            p.Calendar.SelectDate(D(2082, 3, 9));
            T.Check("wpf popup pick reaches field", p.Value == D(2082, 3, 9) && p.Text == "9 Asar 2082");
            T.Eq("wpf picker ValueChanged count", 3, changed);
            p.MaxDate = D(2082, 3, 20);
            T.Check("wpf shared setting reaches calendar", p.Calendar.MaxDate == D(2082, 3, 20));
            p.Text = "2082-04-01";
            T.Check("wpf typed date above max refused", !p.CommitText() && p.InputError == "This date cannot be chosen");
            p.HandleKey(Key.Escape, ModifierKeys.None);
            p.LanguageCode = "ne";
            T.Eq("wpf picker ne", "९ असार २०८२", p.Text);
            p.Value = null;
            T.Check("wpf placeholder shown when empty", p.PlaceholderVisibility == Visibility.Visible && p.PlaceholderText == "मिति छान्नुहोस्");
            p.IsReadOnly = true;
            p.IsDropDownOpen = true;
            T.Check("wpf read-only never opens", !p.IsDropDownOpen);
            // XAML: attribute text goes through the property type converters.
            var parsed = (Grid)System.Windows.Markup.XamlReader.Parse(
                "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:np='clr-namespace:IoNepal.NepaliDate.Wpf;assembly=IoNepal.NepaliDate.Wpf' np:NepaliPickerThemes.Theme='Dark'>" +
                "<np:NepaliCalendar Mode='Range' LanguageCode='en' FirstDayOfWeek='1' WeekendDays='0,6' MinDate='2082-01-05' MaxDate='२०८२-०३-१०' ShowAdDates='True' /></Grid>");
            var xc = (NepaliCalendar)parsed.Children[0];
            T.Check("wpf XAML settings", xc.Mode == NepaliPickerMode.Range && xc.WeekendDays.Length == 2 && xc.MinDate == D(2082, 1, 5) && xc.MaxDate == D(2082, 3, 10) && xc.Title == "Asar 2082", xc.Title + " " + xc.MinDate + " " + xc.MaxDate); // today clamped to MaxDate
            T.Check("wpf XAML theme attached", parsed.Resources.MergedDictionaries.Count == 1);
            var conv = new NepaliDateConverter();
            T.Eq("wpf XAML date converter", (object)D(2080, 1, 1), conv.ConvertFromInvariantString("2080-01-01"));
        }

        // ---------------------------------------------------------------- rendering

        private static BitmapSource Snap(FrameworkElement content, ResourceDictionary? theme = null)
        {
            var host = new Border { Padding = new Thickness(12), Background = new SolidColorBrush(Color.FromRgb(236, 239, 244)), Child = content };
            if (theme != null) host.Resources.MergedDictionaries.Add(theme);
            Layout(host);
            var bmp = new RenderTargetBitmap((int)Math.Ceiling(host.ActualWidth), (int)Math.Ceiling(host.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            bmp.Render(host);
            bmp.Freeze();
            return bmp;
        }

        private static void Save(BitmapSource b, string name)
        {
            if (T.OutDir == null) return;
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(b));
            using var f = File.Create(Path.Combine(T.OutDir, name));
            enc.Save(f);
        }

        private static int Count(BitmapSource b, Color c, int tol)
        {
            int w = b.PixelWidth, h = b.PixelHeight;
            var px = new byte[w * h * 4];
            b.CopyPixels(px, w * 4, 0);
            int n = 0;
            for (int i = 0; i < px.Length; i += 4)
                if (Math.Abs(px[i] - c.B) <= tol && Math.Abs(px[i + 1] - c.G) <= tol && Math.Abs(px[i + 2] - c.R) <= tol) n++;
            return n;
        }

        private static NepaliDayDecoration? Holidays(NepaliDate d) =>
            d.Month == 1 && d.Day == 1 ? new NepaliDayDecoration { DotBrush = Brushes.DarkOrange, Label = "★", Tooltip = "New Year" } : null;

        private static void Render()
        {
            var light = new NepaliCalendar { TodayDate = D(2082, 1, 10), Value = D(2082, 1, 15), DayDecorator = Holidays };
            var b1 = Snap(light);
            Save(b1, "wpf-calendar-ne-light.png");
            T.Check("wpf render: primary selection", Count(b1, Color.FromRgb(0x00, 0x38, 0x93), 2) > 500, Count(b1, Color.FromRgb(0x00, 0x38, 0x93), 2).ToString());
            T.Check("wpf render: weekend colour", Count(b1, Color.FromRgb(0xC8, 0x10, 0x2E), 40) > 30);

            var dark = new NepaliCalendar
            {
                LanguageCode = "en", TodayDate = D(2082, 1, 10), Mode = NepaliPickerMode.Range, ShowAdDates = true, ShowClearButton = true,
                FirstDayOfWeek = 1, SelectedRangeStart = D(2082, 1, 5), SelectedRangeEnd = D(2082, 1, 12),
            };
            var b2 = Snap(dark, NepaliPickerThemes.Dark());
            Save(b2, "wpf-calendar-en-dark-range-ad.png");
            int bg = Count(b2, Color.FromRgb(0x1B, 0x1F, 0x27), 3);
            T.Check("wpf render: dark theme background", bg > b2.PixelWidth * b2.PixelHeight / 4, bg.ToString());
            T.Check("wpf render: range colour", Count(b2, Color.FromRgb(0x2A, 0x3D, 0x66), 3) > 1000);

            var custom = new NepaliCalendar { LanguageCode = "hi", TodayDate = D(2082, 1, 10), Value = D(2082, 1, 10), MinDate = D(2082, 1, 3), MaxDate = D(2082, 1, 28), ShowTodayButton = false };
            custom.Resources[NepaliCalendarResources.PrimaryBrushKey] = new SolidColorBrush(Color.FromRgb(0x00, 0x87, 0x5A));
            custom.Resources[NepaliCalendarResources.CellSizeKey] = 48.0;
            var b3 = Snap(custom);
            Save(b3, "wpf-calendar-hi-custom.png");
            T.Check("wpf render: resource override reaches output", Count(b3, Color.FromRgb(0x00, 0x87, 0x5A), 2) > 800);
            T.Check("wpf render: cell size resource", custom.ActualWidth > 7 * 48);

            var months = new NepaliCalendar { Value = D(2082, 1, 15) };
            NepaliCalendar.TitleCommand.Execute(null, months);
            var b4 = Snap(months);
            Save(b4, "wpf-calendar-month-list.png");
            T.Eq("wpf month list", NepaliCalendarView.Months, months.CurrentView);

            var panel = new StackPanel { Width = 260 };
            panel.Children.Add(new NepaliDatePicker { Value = D(2082, 1, 15), Margin = new Thickness(0, 0, 0, 10) });
            panel.Children.Add(new NepaliDatePicker { LanguageCode = "en" });
            var b5 = Snap(panel);
            Save(b5, "wpf-pickers.png");
            T.Check("wpf render: pickers drawn", Count(b5, Colors.White, 0) > 1000);
        }
    }
}
