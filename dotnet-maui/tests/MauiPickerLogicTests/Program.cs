// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Plain console tests (no test framework, no MAUI) of the MAUI pickers' logic: cell models, header and footer,
// month/year chooser, accessible names, popup result rules, field text and typed input, theme presets, sizes and
// XAML converters (PICKER-SPEC §6). The shared core itself is tested by dotnet-desktop/tests/PickerTests.
using System;
using System.Collections.Generic;
using System.Linq;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Maui;
using IoNepal.NepaliDate.Pickers;

namespace MauiPickerLogicTests
{
    internal static class T
    {
        public static int Passed, Failed;

        public static void Check(string name, bool ok, string? detail = null)
        {
            if (ok) { Passed++; return; }
            Failed++;
            Console.WriteLine("FAIL " + name + (detail != null ? " — " + detail : ""));
        }

        public static void Eq<TV>(string name, TV expected, TV actual) =>
            Check(name, EqualityComparer<TV>.Default.Equals(expected, actual), "expected <" + expected + "> got <" + actual + ">");

        public static void Run(string group, Action body)
        {
            try { body(); }
            catch (Exception e) { Check(group + " threw", false, e.ToString()); }
        }
    }

    internal sealed class FakeDecoration : IDayDecoration
    {
        public string? Label { get; set; }
        public string? Tooltip { get; set; }
        public bool HasDot { get; set; }
    }

    internal static class Program
    {
        private static NepaliDate D(int y, int m, int d) => NepaliDate.Of(y, m, d);

        private static PickerOptions Opt(Action<PickerOptions>? set = null)
        {
            var o = new PickerOptions { TodayOverride = D(2082, 1, 10) };
            set?.Invoke(o);
            return o;
        }

        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            T.Run("grid", Grid);
            T.Run("cells", Cells);
            T.Run("range", Range);
            T.Run("decorations", Decorations);
            T.Run("language", LanguageAndDigits);
            T.Run("header", HeaderAndChooser);
            T.Run("footer", Footer);
            T.Run("dialog", Dialog);
            T.Run("field", Field);
            T.Run("theme", ThemeAndMetrics);
            T.Run("converters", Converters);
            Console.WriteLine($"MAUI picker logic tests: {T.Passed} passed, {T.Failed} failed");
            return T.Failed == 0 ? 0 : 1;
        }

        private static void Grid()
        {
            T.Eq("2082 Baisakh 1 is a Monday", 1, D(2082, 1, 1).Weekday);
            for (int f = 0; f < 7; f++)
            {
                var p = new CalendarPresenter(Opt(o => o.FirstDayOfWeek = f));
                p.State.ShowMonth(2082, 1);
                var s = p.Build();
                int offset = ((1 - f) % 7 + 7) % 7;
                T.Eq($"fdw={f}: 1 Baisakh column", D(2082, 1, 1), s.Days[offset].Date);
                T.Eq($"fdw={f}: label", "१", s.Days[offset].Label);
                T.Eq($"fdw={f}: row/column", (0, offset), (s.Days[offset].Row, s.Days[offset].Column));
                T.Eq($"fdw={f}: first weekday header", BsCalendar.WeekdayShortNames["ne"][f], s.Weekdays[0].Text);
                T.Check($"fdw={f}: Saturday header weekend", s.Weekdays[(6 - f + 7) % 7].Weekend);
                T.Check($"fdw={f}: 42 visible cells", s.Days.All(c => c.Visible));
            }
            var hidden = new CalendarPresenter(Opt(o => o.ShowOtherMonths = false));
            hidden.State.ShowMonth(2082, 1);
            var h = hidden.Build();
            T.Check("showOtherMonths=false: leading cell hidden", !h.Days[0].Visible && !h.Days[0].Enabled && h.Days[0].Description == "");
            T.Check("showOtherMonths=false: 1 Baisakh visible", h.Days[1].Visible);
        }

        private static void Cells()
        {
            var p = new CalendarPresenter(Opt(o => o.IsDateDisabled = d => d.Day == 20));
            p.State.ShowMonth(2082, 1);
            p.State.SetValue(D(2082, 1, 15));
            var s = p.Build();
            DayCellModel Cell(int day) => s.Days.First(c => c.Date == D(2082, 1, day));
            var sel = Cell(15);
            T.Check("selected: filled, on-primary text", sel.Filled && sel.TextRole == CellTextRole.OnPrimary && sel.AdTextRole == CellTextRole.OnPrimary);
            T.Check("selected: no decoration colours", !sel.UseDecorationColors);
            T.Check("selected: accessible name says selected", sel.Description.EndsWith(", छानिएको"), sel.Description);
            var today = Cell(10);
            T.Check("today: ring, not filled", today.TodayRing && !today.Filled);
            T.Check("today: accessible name says today", today.Description.Contains(", आज"), today.Description);
            var sat = Cell(6);
            T.Eq("Saturday text role", CellTextRole.Weekend, sat.TextRole);
            T.Eq("weekday text role", CellTextRole.Normal, Cell(2).TextRole);
            var dis = Cell(20);
            T.Check("disabled: not enabled, struck, disabled colour", !dis.Enabled && dis.Strikethrough && dis.TextRole == CellTextRole.Disabled);
            T.Check("disabled: accessible name says unavailable", dis.Description.EndsWith("उपलब्ध छैन"), dis.Description);
            var other = s.Days[0];
            T.Check("other month: muted and faded", other.TextRole == CellTextRole.Muted && other.Opacity < 1 && other.Enabled);
            T.Eq("in-month opacity", 1.0, Cell(2).Opacity);
            T.Eq("no AD label by default", "", Cell(2).AdLabel);

            var lim = new CalendarPresenter(Opt(o => { o.MinDate = D(2082, 1, 5); o.MaxDate = D(2082, 1, 25); }));
            lim.State.ShowMonth(2082, 1);
            var ls = lim.Build();
            T.Check("before min: disabled", !ls.Days.First(c => c.Date == D(2082, 1, 4)).Enabled);
            T.Check("min itself: enabled", ls.Days.First(c => c.Date == D(2082, 1, 5)).Enabled);
            T.Check("after max: disabled", !ls.Days.First(c => c.Date == D(2082, 1, 26)).Enabled);
            T.Check("limits: no previous/next month", !ls.CanPrevious && !ls.CanNext);
            T.Check("disabled day cannot be picked", !lim.State.PickDay(D(2082, 1, 4)) && lim.State.Value == null);

            var ad = new CalendarPresenter(Opt(o => { o.ShowAdDates = true; o.Language = "en"; }));
            ad.State.ShowMonth(2082, 1);
            var a = ad.Build();
            var first = a.Days.First(c => c.Date == D(2082, 1, 1));
            T.Eq("AD label of 1 Baisakh 2082 (14 Apr 2025)", "14", first.AdLabel);
            T.Eq("AD title", "Apr–May 2025", a.AdTitle);
            T.Eq("title description with AD months", "Baisakh 2082, Apr–May 2025", a.TitleDescription);
            T.Eq("AD text role", CellTextRole.Muted, first.AdTextRole);
        }

        private static void Range()
        {
            var p = new CalendarPresenter(Opt(o => { o.RangeMode = true; o.Language = "en"; }));
            p.State.ShowMonth(2082, 1);
            p.State.PickDay(D(2082, 1, 12));
            var s1 = p.Build();
            var st = s1.Days.First(c => c.Date == D(2082, 1, 12));
            T.Check("range start only: filled, no band", st.Filled && st.Band == CellBand.None);
            T.Check("range start only: accessible name", st.Description.EndsWith(", start of range"), st.Description);
            p.State.PickDay(D(2082, 1, 8));   // before the start: swapped
            T.Eq("range swapped start", D(2082, 1, 8), p.State.RangeStart);
            T.Eq("range swapped end", D(2082, 1, 12), p.State.RangeEnd);
            var s = p.Build();
            DayCellModel Cell(int day) => s.Days.First(c => c.Date == D(2082, 1, day));
            T.Check("start: filled, band to the right", Cell(8).Filled && Cell(8).Band == CellBand.RightHalf);
            T.Check("end: filled, band to the left", Cell(12).Filled && Cell(12).Band == CellBand.LeftHalf);
            T.Check("inside: full band, not filled", Cell(10).Band == CellBand.Full && !Cell(10).Filled);
            T.Check("outside: no band", Cell(13).Band == CellBand.None && Cell(7).Band == CellBand.None);
            T.Check("end: accessible name", Cell(12).Description.EndsWith(", end of range"), Cell(12).Description);
            p.State.PickDay(D(2082, 1, 20));  // third pick starts a new range
            T.Check("third pick: new range", p.State.RangeStart == D(2082, 1, 20) && p.State.RangeEnd == null);
            p.State.PickDay(D(2082, 1, 20));
            var one = p.Build().Days.First(c => c.Date == D(2082, 1, 20));
            T.Check("one-day range: filled, no band", one.Filled && one.Band == CellBand.None);
        }

        private static void Decorations()
        {
            int calls = 0;
            var p = new CalendarPresenter(Opt(o => o.Language = "en"));
            p.Decorator = d =>
            {
                calls++;
                if (d.Day == 13) throw new InvalidOperationException("bad decorator");
                return d.Day == 14 ? new FakeDecoration { Label = "Holi", Tooltip = "Public holiday", HasDot = true } : null;
            };
            p.State.ShowMonth(2082, 1);
            var s = p.Build();
            var c = s.Days.First(x => x.Date == D(2082, 1, 14));
            T.Check("decoration label and dot", c.DecorationLabel == "Holi" && c.HasDot && c.Decoration != null);
            T.Check("tooltip in accessible name", c.Description.Contains(", Public holiday"), c.Description);
            T.Check("decorator called once per visible day", calls == 42, "calls " + calls);
            var bad = s.Days.First(x => x.Date == D(2082, 1, 13));
            T.Check("throwing decorator: no decoration, day usable", bad.Decoration == null && bad.Enabled);
            T.Check("decoration colours allowed on a plain day", c.UseDecorationColors);
        }

        private static void LanguageAndDigits()
        {
            var ne = new CalendarPresenter(Opt());
            ne.State.ShowMonth(2082, 1);
            var n = ne.Build();
            T.Eq("ne title", "वैशाख २०८२", n.Title);
            T.Eq("ne accessible day", "सोमबार, १ वैशाख २०८२", n.Days[1].Description);
            T.Eq("ne previous label", "अघिल्लो महिना", n.PreviousLabel);

            var en = new CalendarPresenter(Opt(o => o.Language = "en"));
            en.State.ShowMonth(2082, 1);
            var e = en.Build();
            T.Eq("en title", "Baisakh 2082", e.Title);
            T.Eq("en accessible day (spec example)", "Monday, 1 Baisakh 2082", e.Days[1].Description);
            T.Eq("en digits", "1", e.Days[1].Label);

            var enDev = new CalendarPresenter(Opt(o => { o.Language = "en"; o.DevanagariDigits = true; }));
            enDev.State.ShowMonth(2082, 1);
            T.Eq("en with Devanagari digits", "Baisakh २०८२", enDev.Build().Title);

            var neAscii = new CalendarPresenter(Opt(o => o.DevanagariDigits = false));
            neAscii.State.ShowMonth(2082, 1);
            T.Eq("ne with ASCII digits", "वैशाख 2082", neAscii.Build().Title);

            var hi = new CalendarPresenter(Opt(o => o.Language = "hi"));
            hi.State.ShowMonth(2082, 1);
            var h = hi.Build();
            T.Eq("hi today button", "आज", h.TodayText);
            T.Eq("hi previous label", "पिछला महीना", h.PreviousLabel);
            T.Eq("hi digits", "१", h.Days[1].Label);
        }

        private static void HeaderAndChooser()
        {
            var p = new CalendarPresenter(Opt(o => o.Language = "en"));
            p.State.ShowMonth(2082, 12);
            T.Check("next across the year end", p.State.Next() && p.State.Year == 2083 && p.State.Month == 1);
            T.Check("previous across the year end", p.State.Previous() && p.State.Year == 2082 && p.State.Month == 12);
            var days = p.Build();
            T.Check("days view: title tappable, hint choose month", days.TitleTappable && days.TitleHint == "Choose month");

            p.State.TitleClicked();
            var months = p.Build();
            T.Eq("months view", PickerView.Months, months.View);
            T.Eq("months: 12 items", 12, months.ChooserItems.Count);
            T.Eq("months: 3 columns x 4 rows", (3, 4), (months.ChooserColumns, months.ChooserRows));
            T.Eq("months: title", "2082", months.Title);
            T.Check("months: current month marked", months.ChooserItems[11].Current && !months.ChooserItems[0].Current);
            T.Eq("months: item description", "Baisakh 2082", months.ChooserItems[0].Description);
            T.Check("months: title hint choose year", months.TitleTappable && months.TitleHint == "Choose year");
            T.Eq("months: previous label", "Previous year", months.PreviousLabel);

            p.State.TitleClicked();
            var years = p.Build();
            T.Eq("years view", PickerView.Years, years.View);
            T.Eq("years: 20 items", 20, years.ChooserItems.Count);
            T.Eq("years: 4 columns x 5 rows", (4, 5), (years.ChooserColumns, years.ChooserRows));
            T.Eq("years: page title", "2080–2099", years.Title);
            T.Check("years: title not tappable", !years.TitleTappable);
            T.Eq("years: next label", "Next years", years.NextLabel);

            T.Check("pick year → months", p.State.PickYear(2090) && p.State.View == PickerView.Months);
            T.Check("pick month → days", p.State.PickMonth(5) && p.State.View == PickerView.Days && p.State.Year == 2090 && p.State.Month == 5);

            var sel = new CalendarPresenter(Opt(o => o.Language = "en"));
            sel.State.SetValue(D(2082, 3, 3));
            sel.State.ShowMonthList();
            var ms = sel.Build();
            T.Check("months: selected item on-primary", ms.ChooserItems[2].Selected && ms.ChooserItems[2].TextRole == CellTextRole.OnPrimary);
            T.Check("months: selected description", ms.ChooserItems[2].Description.EndsWith(", selected"));

            var lim = new CalendarPresenter(Opt(o => { o.Language = "en"; o.MinDate = D(2082, 4, 1); o.MaxDate = D(2083, 2, 1); }));
            lim.State.ShowMonth(2082, 5);
            lim.State.ShowMonthList();
            var lm = lim.Build();
            T.Check("months outside limits disabled", !lm.ChooserItems[2].Enabled && lm.ChooserItems[3].Enabled
                && lm.ChooserItems[2].TextRole == CellTextRole.Disabled && lm.ChooserItems[2].Description.EndsWith(", unavailable"));
            T.Check("disabled month cannot be picked", !lim.State.PickMonth(3));
            lim.State.ShowYearList();
            var ly = lim.Build();
            T.Check("years outside limits disabled", ly.ChooserItems.Where(i => i.Enabled).Select(i => i.Value).SequenceEqual(new[] { 2082, 2083 }));
        }

        private static void Footer()
        {
            var inline = new CalendarPresenter(Opt(o => o.Language = "en")).Build();
            T.Check("inline: Today only", inline.ShowToday && !inline.ShowClear && !inline.ShowCancel && !inline.ShowOk && inline.ShowFooter);
            var none = new CalendarPresenter(Opt(o => o.ShowTodayButton = false)).Build();
            T.Check("no buttons: no footer", !none.ShowFooter);
            var clear = new CalendarPresenter(Opt(o => o.ShowClearButton = true)).Build();
            T.Eq("ne clear text", "हटाउनुहोस्", clear.ClearText);

            var single = new CalendarPresenter(Opt()) { DialogMode = true }.Build();
            T.Check("dialog single: Cancel, no OK", single.ShowCancel && !single.ShowOk);
            var rp = new CalendarPresenter(Opt(o => { o.RangeMode = true; o.Language = "en"; })) { DialogMode = true };
            var r0 = rp.Build();
            T.Check("dialog range: Cancel and OK", r0.ShowCancel && r0.ShowOk && r0.OkText == "OK" && r0.CancelText == "Cancel");
            T.Check("dialog range: OK enabled when empty", r0.OkEnabled);
            rp.State.ShowMonth(2082, 1);
            rp.State.PickDay(D(2082, 1, 3));
            T.Check("dialog range: OK disabled with only a start", !rp.Build().OkEnabled);
            rp.State.PickDay(D(2082, 1, 9));
            T.Check("dialog range: OK enabled when complete", rp.Build().OkEnabled);
        }

        private static void Dialog()
        {
            var o = Opt();
            var st = new CalendarState(o);
            var single = new DialogSession(st, false);
            NepaliDatePickerResult? got = null;
            int count = 0;
            single.Completed += r => { got = r; count++; };
            st.ShowMonth(2082, 1);
            st.PickDay(D(2082, 1, 5));
            T.Check("single: a pick finishes", got != null && !got.IsCancelled && got.Value == D(2082, 1, 5));
            st.PickDay(D(2082, 1, 6));
            single.Cancel();
            T.Check("single: finishes once", count == 1 && got!.Value == D(2082, 1, 5));

            var st2 = new CalendarState(Opt());
            var s2 = new DialogSession(st2, false);
            st2.SetValue(D(2082, 1, 5));
            st2.Clear();
            T.Check("single: Clear finishes with null", s2.Result != null && !s2.Result.IsCancelled && s2.Result.Value == null);

            var st3 = new CalendarState(Opt());
            var s3 = new DialogSession(st3, false);
            st3.PickToday();
            T.Check("single: Today finishes with today", s3.Result != null && s3.Result.Value == D(2082, 1, 10));

            var st4 = new CalendarState(Opt());
            var s4 = new DialogSession(st4, false);
            s4.Cancel();
            T.Check("cancel: cancelled result", s4.Result != null && s4.Result.IsCancelled && s4.Result.Value == null);
            T.Check("cancel: shared Cancelled instance", ReferenceEquals(s4.Result, NepaliDatePickerResult.Cancelled));

            var ro = Opt(x => x.RangeMode = true);
            var st5 = new CalendarState(ro);
            var s5 = new DialogSession(st5, true);
            st5.ShowMonth(2082, 1);
            st5.PickDay(D(2082, 1, 3));
            T.Check("range: start does not finish", !s5.IsCompleted);
            T.Check("range: OK refused with only a start", !s5.Ok() && !s5.IsCompleted);
            st5.PickDay(D(2082, 1, 9));
            T.Check("range: end does not finish (waits for OK)", !s5.IsCompleted);
            T.Check("range: OK finishes", s5.Ok() && s5.Result!.RangeStart == D(2082, 1, 3) && s5.Result.RangeEnd == D(2082, 1, 9) && s5.Result.Value == null);
            T.Check("range: OK again refused", !s5.Ok());

            var st6 = new CalendarState(Opt(x => x.RangeMode = true));
            var s6 = new DialogSession(st6, true);
            st6.SetRange(D(2082, 1, 3), D(2082, 1, 9));
            st6.Clear();
            T.Check("range: Clear waits for OK", !s6.IsCompleted);
            T.Check("range: OK after Clear gives an empty range", s6.Ok() && s6.Result!.RangeStart == null && s6.Result.RangeEnd == null && !s6.Result.IsCancelled);
        }

        private static void Field()
        {
            var ne = Opt();
            T.Eq("ne display", "१५ वैशाख २०८२", FieldLogic.DisplayText(ne, D(2082, 1, 15), null, null));
            T.Eq("empty display", "", FieldLogic.DisplayText(ne, null, null, null));
            T.Eq("ne placeholder", "मिति छान्नुहोस्", FieldLogic.Placeholder(ne));
            T.Eq("ne accessible name", "मिति छान्नुहोस्, १५ वैशाख २०८२", FieldLogic.AccessibleName(ne, "१५ वैशाख २०८२"));
            var en = Opt(o => { o.Language = "en"; o.DisplayFormat = "yyyy-MM-dd"; });
            T.Eq("en display with format", "2082-01-15", FieldLogic.DisplayText(en, D(2082, 1, 15), null, null));
            T.Eq("custom placeholder", "Pick", FieldLogic.Placeholder(Opt(o => o.Placeholder = "Pick")));
            var enr = Opt(o => { o.Language = "en"; o.RangeMode = true; });
            T.Eq("range display", "3 Baisakh 2082 – 9 Baisakh 2082", FieldLogic.DisplayText(enr, null, D(2082, 1, 3), D(2082, 1, 9)));
            T.Eq("range placeholder", "Select date range", FieldLogic.Placeholder(enr));
            T.Eq("range accessible name", "Choose date range", FieldLogic.AccessibleName(enr, ""));

            var c1 = FieldLogic.Commit("2082-01-15", ne, "");
            T.Check("typed ISO", c1.Ok && !c1.Unchanged && c1.Result.Value == D(2082, 1, 15));
            var c2 = FieldLogic.Commit("२०८२/१/१५", ne, "");
            T.Check("typed Devanagari", c2.Ok && c2.Result.Value == D(2082, 1, 15));
            var c3 = FieldLogic.Commit("15 Baisakh 2082", ne, "");
            T.Check("typed month name", c3.Ok && c3.Result.Value == D(2082, 1, 15));
            var c4 = FieldLogic.Commit("2082-13-40", ne, "");
            T.Check("invalid: ne error text", !c4.Ok && c4.ErrorText == "सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५", c4.ErrorText);
            var c5 = FieldLogic.Commit("hello", Opt(o => o.Language = "en"), "");
            T.Eq("invalid: en error text", "Enter a valid date, for example 2082-01-15", c5.ErrorText);
            var c6 = FieldLogic.Commit("hello", Opt(o => o.Language = "hi"), "");
            T.Eq("invalid: hi error text", "सही तारीख लिखें, जैसे २०८२-०१-१५", c6.ErrorText);
            var c7 = FieldLogic.Commit("2082-01-20", Opt(o => { o.Language = "en"; o.MaxDate = D(2082, 1, 19); }), "");
            T.Check("out of limits: error", !c7.Ok && c7.ErrorText == "This date cannot be chosen");
            var c8 = FieldLogic.Commit("  ", ne, "१५ वैशाख २०८२");
            T.Check("empty text clears", c8.Ok && !c8.Unchanged && c8.Result.Value == null);
            var odd = Opt(o => o.DisplayFormat = "EEEE, d MMMM");
            string shown = FieldLogic.DisplayText(odd, D(2082, 1, 15), null, null);
            var c9 = FieldLogic.Commit(shown + " ", odd, shown);
            T.Check("unchanged text (even an unparsable format) is accepted", c9.Ok && c9.Unchanged);
            var c10 = FieldLogic.Commit("2082-01-09 – 2082-01-03", enr, "");
            T.Check("typed range ordered", c10.Ok && c10.Result.Start == D(2082, 1, 3) && c10.Result.End == D(2082, 1, 9));
        }

        private static void ThemeAndMetrics()
        {
            T.Check("Light preset", ThemePalette.For(NepaliPickerTheme.Light, true) == ThemePalette.Light);
            T.Check("Dark preset", ThemePalette.For(NepaliPickerTheme.Dark, false) == ThemePalette.Dark);
            T.Check("System follows app: dark", ThemePalette.For(NepaliPickerTheme.System, true) == ThemePalette.Dark);
            T.Check("System follows app: light", ThemePalette.For(NepaliPickerTheme.System, false) == ThemePalette.Light);
            T.Eq("light primary = web picker", "#003893", ThemePalette.Light.Primary);
            T.Eq("light weekend = web picker", "#C8102E", ThemePalette.Light.Weekend);
            T.Eq("dark surface = web picker", "#1B1F27", ThemePalette.Dark.Surface);
            foreach (var p in new[] { ThemePalette.Light, ThemePalette.Dark })
                foreach (var c in new[] { p.Primary, p.OnPrimary, p.Surface, p.Header, p.Text, p.Muted, p.Weekend, p.Disabled, p.Range, p.Border })
                    T.Check("colour is #RRGGBB: " + c, c.Length == 7 && c[0] == '#' && c.Skip(1).All(Uri.IsHexDigit));
            T.Eq("default cell = 44 (touch target)", 44.0, Metrics.DefaultCellSize);
            T.Eq("cell floor", 24.0, Metrics.Cell(3));
            T.Eq("cell NaN", 24.0, Metrics.Cell(double.NaN));
            T.Eq("cell kept", 50.0, Metrics.Cell(50));
            T.Eq("circle", 40.0, Metrics.Circle(44));
            T.Eq("weekday row", 33.0, Metrics.WeekdayRow(44));
            T.Eq("grid width", 308.0, Metrics.GridWidth(44));
            T.Eq("days height", 33.0 + 264.0, Metrics.DaysHeight(44));
            T.Eq("AD font", 8.7, Metrics.AdFont(14));
            T.Eq("radius floor", 0.0, Metrics.Radius(-2));
        }

        private static void Converters()
        {
            var dc = new NepaliDateTypeConverter();
            T.Eq("date converter ISO", (object?)D(2082, 1, 15), dc.ConvertFrom(null, null, "2082-01-15"));
            T.Eq("date converter Devanagari", (object?)D(2082, 1, 15), dc.ConvertFrom(null, null, "२०८२-०१-१५"));
            T.Check("date converter empty → null", dc.ConvertFrom(null, null, " ") == null);
            bool threw = false;
            try { dc.ConvertFrom(null, null, "nope"); } catch (FormatException) { threw = true; }
            T.Check("date converter invalid throws", threw);
            T.Eq("date converter to string", (object?)"2082-01-15", dc.ConvertTo(null, null, D(2082, 1, 15), typeof(string)));
            var wc = new WeekdayListTypeConverter();
            T.Check("weekday converter", ((int[])wc.ConvertFrom(null, null, "0, 6")!).SequenceEqual(new[] { 0, 6 }));
            T.Eq("weekday converter to string", (object?)"5,6", wc.ConvertTo(null, null, new[] { 5, 6 }, typeof(string)));
        }
    }
}
