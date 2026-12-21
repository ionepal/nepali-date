// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Demo of the WinForms Nepali date pickers. Every date follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed
// Jyotis Patro calendar standard built on the Surya Siddhanta.
using System;
using System.Drawing;
using System.Windows.Forms;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.WinForms;

namespace DesktopDemo
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
#if NET5_0_OR_GREATER
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new DemoForm());
        }
    }

    internal sealed class DemoForm : Form
    {
        private readonly Label _log = new Label { AutoSize = false, Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(12, 6, 12, 6) };

        public DemoForm()
        {
            Text = "ionepal Nepali Date — desktop pickers";
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(236, 239, 244);
            ClientSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), AutoScroll = true };
            Controls.Add(flow);
            Controls.Add(_log);

            // 1. Inline calendar in Nepali with holidays and Saturdays as weekend.
            var inline = new NepaliMonthCalendar
            {
                Value = NepaliDate.Today(),
                DayDecorator = Holidays,
                ShowClearButton = true,
                Margin = new Padding(8),
            };
            inline.ValueChanged += (s, e) => Show("Calendar: " + inline.Value?.Format("EEEE, d MMMM yyyy", "ne"));
            inline.MonthChanged += (s, e) => Show($"Month shown: {e.Year}-{e.Month:00}");
            flow.Controls.Add(Box("Inline calendar (ne)", inline));

            // 2. Range in English, Monday first, AD dates, dark theme.
            var range = new NepaliMonthCalendar
            {
                Mode = NepaliPickerMode.Range,
                Language = "en",
                FirstDayOfWeek = 1,
                WeekendDays = new[] { 0, 6 },
                ShowAdDates = true,
                Theme = NepaliPickerTheme.Dark,
                Margin = new Padding(8),
            };
            range.RangeChanged += (s, e) => Show($"Range: {range.SelectedRangeStart} – {range.SelectedRangeEnd}");
            flow.Controls.Add(Box("Range, English, dark, AD dates", range));

            // 3. Drop-down fields.
            var fields = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(8) };
            var dob = new NepaliDatePicker { Width = 260, MaxDate = NepaliDate.Today(), Placeholder = "जन्म मिति" };
            dob.ValueChanged += (s, e) => Show("Date of birth: " + dob.Value + " (AD " + dob.ValueAd?.ToString("yyyy-MM-dd") + ")");
            fields.Controls.Add(Caption("Date of birth (ne, up to today)"));
            fields.Controls.Add(dob);

            var weekday = new NepaliDatePicker
            {
                Width = 260, Language = "en", DisplayFormat = "EEE, d MMMM yyyy",
                IsDateDisabled = d => d.Weekday == 6, ShowClearButton = true,
            };
            fields.Controls.Add(Caption("Working day (en, Saturdays disabled)"));
            fields.Controls.Add(weekday);

            var hindi = new NepaliDatePicker { Width = 260, Language = "hi", PrimaryColor = Color.FromArgb(0x00, 0x87, 0x5A), CellSize = 44 };
            fields.Controls.Add(Caption("Hindi, custom colour and cell size"));
            fields.Controls.Add(hindi);

            var fy = NepaliDate.Today().FiscalYear;
            var fiscal = new NepaliDatePicker
            {
                Width = 260, Mode = NepaliPickerMode.Range, Language = "en", DevanagariDigits = false, DisplayFormat = "yyyy-MM-dd",
                MinDate = NepaliDate.FiscalYearStart(fy), MaxDate = NepaliDate.FiscalYearEnd(fy),
            };
            fiscal.RangeChanged += (s, e) => Show($"Fiscal-year range: {fiscal.SelectedRangeStart} – {fiscal.SelectedRangeEnd}");
            fields.Controls.Add(Caption("Range within this fiscal year"));
            fields.Controls.Add(fiscal);

            var darkField = new NepaliDatePicker { Width = 260, Theme = NepaliPickerTheme.Dark, ShowAdDates = true };
            fields.Controls.Add(Caption("Dark field with AD dates"));
            fields.Controls.Add(darkField);
            flow.Controls.Add(fields);

            Show("Every date follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०).");
        }

        private static NepaliDayDecoration? Holidays(NepaliDate d)
        {
            if (d.Month == 1 && d.Day == 1) return new NepaliDayDecoration { DotColor = Color.DarkOrange, Label = "★", Tooltip = "नयाँ वर्ष" };
            if (d.Month == 2 && d.Day == 15) return new NepaliDayDecoration { DotColor = Color.SeaGreen, Tooltip = "Event" };
            return null;
        }

        private static Control Caption(string text) => new Label { Text = text, AutoSize = true, Margin = new Padding(0, 10, 0, 4) };

        private static Control Box(string title, Control content)
        {
            var panel = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(8) };
            panel.Controls.Add(Caption(title));
            panel.Controls.Add(content);
            return panel;
        }

        private void Show(string text) => _log.Text = text;
    }
}
