// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Tests of the WinForms controls: properties, keys through public methods, events, binding, accessibility, and
// rendering to PNGs (Control.DrawToBitmap; no window is shown).
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.WinForms;

namespace PickerTests
{
    internal static class WinFormsTests
    {
        private static NepaliDate D(int y, int m, int d) => NepaliDate.Of(y, m, d);

        private sealed class Row : INotifyPropertyChanged
        {
            private DateTime? _date;
            public DateTime? Date { get => _date; set { _date = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Date))); } }
            public event PropertyChangedEventHandler? PropertyChanged;
        }

        public static void Run()
        {
            Calendar();
            Picker();
            Binding();
            Accessibility();
            Render();
            Console.WriteLine("winforms done");
        }

        private static void Calendar()
        {
            using var cal = new NepaliMonthCalendar { TodayDate = D(2082, 1, 10) };
            T.Eq("wf default language", "ne", cal.Language);
            T.Eq("wf default mode", NepaliPickerMode.Single, cal.Mode);
            T.Check("wf default weekend [6]", cal.WeekendDays.Length == 1 && cal.WeekendDays[0] == 6);
            int valueChanged = 0, monthChanged = 0;
            cal.ValueChanged += (s, e) => valueChanged++;
            cal.MonthChanged += (s, e) => monthChanged++;
            cal.Value = D(2082, 1, 15);
            T.Check("wf value shows its month", cal.DisplayYear == 2082 && cal.DisplayMonth == 1);
            T.Eq("wf ValueAd", new DateTime(2025, 4, 28), cal.ValueAd);
            T.Eq("wf focus = value", D(2082, 1, 15), cal.FocusedDate);
            T.Check("wf Right key", cal.HandleKey(Keys.Right) && cal.FocusedDate == D(2082, 1, 16));
            T.Check("wf PageDown key", cal.HandleKey(Keys.PageDown) && cal.DisplayMonth == 2 && cal.FocusedDate == D(2082, 2, 16));
            T.Check("wf Shift+PageUp key", cal.HandleKey(Keys.PageUp | Keys.Shift) && cal.DisplayYear == 2081);
            T.Check("wf Enter selects", cal.HandleKey(Keys.Enter) && cal.Value == D(2081, 2, 16));
            T.Eq("wf ValueChanged count", 2, valueChanged);
            T.Check("wf MonthChanged raised", monthChanged >= 2);
            T.Check("wf Escape not handled in days view", !cal.HandleKey(Keys.Escape));
            cal.ShowMonth(2081, 12);
            T.Check("wf next over year end", cal.NextMonth() && cal.DisplayYear == 2082 && cal.DisplayMonth == 1);
            cal.MinDate = D(2082, 1, 5);
            cal.MaxDate = D(2082, 1, 25);
            T.Check("wf no previous at min", !cal.PreviousMonth() && !cal.NextMonth());
            T.Check("wf can't select before min", !cal.SelectDate(D(2082, 1, 2)));
            T.Check("wf End clamps to max", cal.HandleKey(Keys.PageDown) && cal.FocusedDate == D(2082, 1, 25));
            cal.IsDateDisabled = d => d.Day == 20;
            T.Check("wf disabled day refused", !cal.SelectDate(D(2082, 1, 20)));
            T.Check("wf ok day", cal.SelectDate(D(2082, 1, 21)) && cal.Value == D(2082, 1, 21));
            cal.Clear();
            T.Check("wf clear", cal.Value == null && cal.ValueAd == null);
            cal.ValueAd = new DateTime(2025, 4, 14);
            T.Eq("wf set ValueAd", D(2082, 1, 1), cal.Value);

            using var r = new NepaliMonthCalendar { Mode = NepaliPickerMode.Range };
            int rc = 0;
            r.RangeChanged += (s, e) => rc++;
            r.SelectDate(D(2082, 1, 10));
            r.SelectDate(D(2082, 1, 3));
            T.Check("wf range swapped", r.SelectedRangeStart == D(2082, 1, 3) && r.SelectedRangeEnd == D(2082, 1, 10) && rc == 2);
            var conv = new WeekdayListConverter();
            T.Check("wf weekday converter", conv.ConvertFromInvariantString("0,6") is int[] a && a.Length == 2 && conv.ConvertToInvariantString(a) == "0,6");
            T.Eq("wf date converter", (object)D(2082, 1, 15), new NepaliDateConverter().ConvertFromInvariantString("२०८२-०१-१५"));
            r.Theme = NepaliPickerTheme.Dark;
            T.Eq("wf dark preset background", Color.FromArgb(255, 0x1B, 0x1F, 0x27), r.BackgroundColor);
            r.PrimaryColor = Color.Green;
            T.Check("wf override survives theme", r.PrimaryColor == Color.Green && r.TodayBorderColor == Color.Green);
            r.Theme = NepaliPickerTheme.Light;
            T.Check("wf override kept after preset switch", r.PrimaryColor == Color.Green);
        }

        private static void Picker()
        {
            using var p = new NepaliDatePicker { Language = "en", Width = 220 };
            p.CreateControl();
            int changes = 0;
            p.ValueChanged += (s, e) => changes++;
            p.Value = D(2082, 1, 15);
            T.Eq("wf picker text", "15 Baisakh 2082", p.Text);
            p.Text = "२०८२/०२/०३";
            T.Check("wf picker commit typed", p.CommitText() && p.Value == D(2082, 2, 3) && p.Text == "3 Jestha 2082");
            p.Text = "2082-15-01";
            T.Check("wf picker invalid typed", !p.CommitText() && p.Value == D(2082, 2, 3) && p.InputError == "Enter a valid date, for example 2082-01-15");
            T.Check("wf picker Escape undoes", p.HandleKey(Keys.Escape) && p.InputError == null && p.Text == "3 Jestha 2082");
            p.Text = "5 Shrawan 2082";
            T.Check("wf picker Enter commits", p.HandleKey(Keys.Enter) && p.Value == D(2082, 4, 5));
            T.Eq("wf picker ValueChanged", 3, changes);
            T.Check("wf dropdown calendar shares value", p.DropDownCalendar.Value == D(2082, 4, 5));
            p.DropDownCalendar.SelectDate(D(2082, 4, 9));
            T.Check("wf picking in the popup calendar updates field", p.Value == D(2082, 4, 9) && p.Text == "9 Shrawan 2082" && changes == 4);
            p.DisplayFormat = "yyyy-MM-dd";
            T.Eq("wf display format", "2082-04-09", p.Text);
            p.Language = "ne";
            T.Eq("wf ne digits in field", "२०८२-०४-०९", p.Text);
            p.DevanagariDigits = false;
            T.Eq("wf ne with ascii digits", "2082-04-09", p.Text);
            p.Text = "";
            T.Check("wf empty clears", p.CommitText() && p.Value == null);
            p.Mode = NepaliPickerMode.Range;
            p.Text = "2082-01-10 - 2082-01-01";
            T.Check("wf range typed", p.CommitText() && p.SelectedRangeStart == D(2082, 1, 1) && p.SelectedRangeEnd == D(2082, 1, 10));
            T.Eq("wf range text", "2082-01-01 – 2082-01-10", p.Text);
            p.ReadOnly = true;
            p.ShowDropDown();
            T.Check("wf read-only never opens", !p.DroppedDown);
        }

        private static void Binding()
        {
            var row = new Row { Date = new DateTime(2025, 4, 14) };
            // As on a form: the control exists, then gets a binding context, then the binding.
            using var p = new NepaliDatePicker();
            p.CreateControl();
            p.BindingContext = new BindingContext();
            p.DataBindings.Add("ValueAd", row, "Date", true, DataSourceUpdateMode.OnPropertyChanged);
            T.Eq("wf binding reads DateTime", D(2082, 1, 1), p.Value);
            p.Value = D(2082, 1, 2);
            T.Eq("wf binding writes DateTime", new DateTime(2025, 4, 15), row.Date);
            row.Date = null;
            T.Eq("wf binding null", (NepaliDate?)null, p.Value);
        }

        private static void Accessibility()
        {
            using var cal = new NepaliMonthCalendar { Language = "en", TodayDate = D(2082, 1, 10), Value = D(2082, 1, 1) };
            cal.CreateControl();
            var acc = cal.AccessibilityObject;
            AccessibleObject? first = null;
            int count = acc.GetChildCount();
            for (int i = 0; i < count; i++)
            {
                var c = acc.GetChild(i);
                if (c != null && c.Name != null && c.Name.StartsWith("Monday, 1 Baisakh 2082")) { first = c; break; }
            }
            T.Check("wf accessible day name", first != null && first.Name == "Monday, 1 Baisakh 2082, selected", first?.Name);
            T.Check("wf accessible role cell", first != null && first.Role == AccessibleRole.Cell);
            T.Check("wf accessible selected state", first != null && (first.State & AccessibleStates.Selected) != 0);
            T.Eq("wf accessible previous button", "Previous month", acc.GetChild(0)?.Name);
            acc.GetChild(2)?.DoDefaultAction();
            T.Eq("wf accessible next press", 2, cal.DisplayMonth);
            cal.Language = "ne";
            string expectNe = BsCalendar.WeekdayNames["ne"][D(2082, 2, 1).Weekday] + ", १ जेठ २०८२";
            bool neName = false;
            for (int i = 0; i < acc.GetChildCount(); i++) if (acc.GetChild(i)?.Name?.StartsWith(expectNe) == true) neName = true;
            T.Check("wf accessible name in Nepali", neName);
        }

        // ---------------------------------------------------------------- rendering

        private static Bitmap Draw(Control c)
        {
            c.CreateControl();
            var bmp = new Bitmap(c.Width, c.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.Clear(Color.FromArgb(255, 236, 239, 244));
            c.DrawToBitmap(bmp, new Rectangle(0, 0, c.Width, c.Height));
            return bmp;
        }

        private static void Save(Bitmap b, string name)
        {
            if (T.OutDir != null) b.Save(Path.Combine(T.OutDir, name), ImageFormat.Png);
        }

        private static int Count(Bitmap b, Color c, int tolerance = 6)
        {
            int n = 0;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    var p = b.GetPixel(x, y);
                    if (Math.Abs(p.R - c.R) <= tolerance && Math.Abs(p.G - c.G) <= tolerance && Math.Abs(p.B - c.B) <= tolerance) n++;
                }
            return n;
        }

        private static readonly Font UiFont = new Font("Segoe UI", 10f);

        private static NepaliDayDecoration? Holidays(NepaliDate d)
        {
            if (d.Month == 1 && d.Day == 1) return new NepaliDayDecoration { DotColor = Color.FromArgb(0xE8, 0x8A, 0x00), Tooltip = "New Year", Label = "★" };
            if (d.Month == 1 && d.Day == 18) return new NepaliDayDecoration { DotColor = Color.FromArgb(0x2E, 0x7D, 0x32), Tooltip = "Event" };
            return null;
        }

        private static void Render()
        {
            Color lightPrimary = Color.FromArgb(0x00, 0x38, 0x93);
            using (var cal = new NepaliMonthCalendar { Font = UiFont, TodayDate = D(2082, 1, 10), Value = D(2082, 1, 15), DayDecorator = Holidays })
            {
                using var b = Draw(cal);
                Save(b, "wf-calendar-ne-light.png");
                T.Check("wf render: size from cell size", cal.Width == 7 * 40 + 16, cal.Size.ToString());
                T.Check("wf render: selection in primary colour", Count(b, lightPrimary, 2) > 500, Count(b, lightPrimary, 2).ToString());
                T.Check("wf render: weekend colour present", Count(b, Color.FromArgb(0xC8, 0x10, 0x2E), 40) > 30);
            }
            using (var cal = new NepaliMonthCalendar
            {
                Font = UiFont, Language = "en", Theme = NepaliPickerTheme.Dark, ShowAdDates = true, ShowClearButton = true,
                FirstDayOfWeek = 1, Mode = NepaliPickerMode.Range, TodayDate = D(2082, 1, 10), WeekendDays = new[] { 0, 6 },
            })
            {
                cal.SetRange(D(2082, 1, 5), D(2082, 1, 12));
                using var b = Draw(cal);
                Save(b, "wf-calendar-en-dark-range-ad.png");
                int dark = Count(b, Color.FromArgb(0x1B, 0x1F, 0x27), 3);
                T.Check("wf render: dark background", dark > b.Width * b.Height / 4, dark.ToString());
                T.Check("wf render: range colour", Count(b, Color.FromArgb(0x2A, 0x3D, 0x66), 3) > 1000);
                T.Check("wf render: taller with AD dates", cal.Height > new NepaliMonthCalendar().Height);
            }
            using (var cal = new NepaliMonthCalendar
            {
                Font = UiFont, Language = "hi", PrimaryColor = Color.FromArgb(0x00, 0x87, 0x5A), CellSize = 48, BorderRadius = 4,
                TodayDate = D(2082, 1, 10), Value = D(2082, 1, 10), MinDate = D(2082, 1, 3), MaxDate = D(2082, 1, 28), ShowTodayButton = false,
            })
            {
                using var b = Draw(cal);
                Save(b, "wf-calendar-hi-custom.png");
                T.Check("wf render: custom primary reaches output", Count(b, Color.FromArgb(0x00, 0x87, 0x5A), 2) > 800);
                T.Check("wf render: cell size reaches output", cal.Width == 7 * 48 + 16);
                T.Check("wf render: disabled colour present", Count(b, Color.FromArgb(0xC4, 0xC9, 0xD3), 20) > 20);
            }
            using (var cal = new NepaliMonthCalendar { Font = UiFont, Value = D(2082, 1, 15) })
            {
                cal.AccessibilityObject.GetChild(1)?.DoDefaultAction(); // the title: month list
                using var b = Draw(cal);
                Save(b, "wf-calendar-month-list.png");
                T.Eq("wf month list view", "Months", cal.CurrentView);
                cal.AccessibilityObject.GetChild(1)?.DoDefaultAction();
                using var b2 = Draw(cal);
                Save(b2, "wf-calendar-year-list.png");
                T.Eq("wf year list view", "Years", cal.CurrentView);
            }
            using (var form = new Panel { Width = 300, Height = 120, BackColor = Color.FromArgb(236, 239, 244) })
            {
                var p1 = new NepaliDatePicker { Font = UiFont, Left = 10, Top = 10, Width = 260, Value = D(2082, 1, 15) };
                var p2 = new NepaliDatePicker { Font = UiFont, Left = 10, Top = 50, Width = 260, Language = "en", Theme = NepaliPickerTheme.Dark };
                form.Controls.Add(p1);
                form.Controls.Add(p2);
                using var b = Draw(form);
                Save(b, "wf-pickers.png");
                T.Check("wf render: picker drawn", Count(b, Color.White, 0) > 1000);
                using var c = Draw(p1.DropDownCalendar);
                Save(c, "wf-picker-dropdown-calendar.png");
            }
        }
    }
}
