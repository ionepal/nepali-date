// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Tests of the shared, UI-free picker core (PICKER-SPEC §6).
using System;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Pickers;

namespace PickerTests
{
    internal static class CoreTests
    {
        private static NepaliDate D(int y, int m, int d) => NepaliDate.Of(y, m, d);

        public static void Run()
        {
            Grid();
            Navigation();
            Limits();
            Disabled();
            Range();
            Typing();
            LanguageAndDigits();
            Keyboard();
            Lists();
            Console.WriteLine("core done");
        }

        private static void Grid()
        {
            T.Eq("2082 Baisakh 1 is a Monday", 1, D(2082, 1, 1).Weekday);
            for (int f = 0; f < 7; f++)
            {
                var o = new PickerOptions { FirstDayOfWeek = f };
                var v = PickerCore.BuildMonth(2082, 1, o, null, null, null, null);
                int offset = ((1 - f) % 7 + 7) % 7;
                T.Eq($"grid fdw={f}: 1 Baisakh at column {offset}", D(2082, 1, 1), v.Cells[offset].Date);
                T.Eq($"grid fdw={f}: first header weekday", f, v.Weekdays[0].Weekday);
                T.Check($"grid fdw={f}: consecutive days", v.Cells[41].Date!.Value.ToJdn() - v.Cells[0].Date!.Value.ToJdn() == 41);
                T.Check($"grid fdw={f}: cell before is other month", offset == 0 || !v.Cells[offset - 1].InMonth);
                int len = D(2082, 1, 1).LengthOfMonth();
                T.Eq($"grid fdw={f}: last day", D(2082, 1, len), v.Cells[offset + len - 1].Date);
                T.Check($"grid fdw={f}: Saturday column weekend", v.Weekdays[(6 - f + 7) % 7].Weekend);
            }
            var hidden = PickerCore.BuildMonth(2082, 1, new PickerOptions { ShowOtherMonths = false }, null, null, null, null);
            T.Check("showOtherMonths=false hides other months", hidden.Cells[0].Hidden && hidden.Cells[0].Label == "" && hidden.Cells[0].Disabled);
            var today = PickerCore.BuildMonth(2082, 1, new PickerOptions { TodayOverride = D(2082, 1, 10) }, D(2082, 1, 15), null, null, null);
            T.Check("today flag", today.Cells[1 + 9].Today && !today.Cells[1 + 10].Today);
            T.Check("selected flag", today.Cells[1 + 14].Selected);
            T.Check("weekend flag (Saturday 2082-01-06)", today.Cells[1 + 5].Weekend && D(2082, 1, 6).Weekday == 6);
            var wk = PickerCore.BuildMonth(2082, 1, new PickerOptions { WeekendDays = new[] { 0, 6 } }, null, null, null, null);
            T.Check("weekendDays [0,6]", wk.Weekdays[0].Weekend && wk.Weekdays[6].Weekend && !wk.Weekdays[1].Weekend);
        }

        private static void Navigation()
        {
            var o = new PickerOptions();
            T.Check("shift month over year end", PickerCore.ShiftMonth(2081, 12, 1, out int y, out int m) && y == 2082 && m == 1);
            T.Check("shift month back over year start", PickerCore.ShiftMonth(2082, 1, -1, out y, out m) && y == 2081 && m == 12);
            T.Check("shift outside library", !PickerCore.ShiftMonth(BsCalendar.LastYear, 12, 1, out _, out _));
            var s = new CalendarState(o);
            s.ShowMonth(2081, 12);
            int changes = 0;
            s.MonthChanged += (a, b) => changes++;
            T.Check("Next from Chaitra 2081", s.Next() && s.Year == 2082 && s.Month == 1);
            T.Check("Previous back to Chaitra 2081", s.Previous() && s.Year == 2081 && s.Month == 12);
            T.Eq("MonthChanged raised twice", 2, changes);
            T.Check("at library start no previous", !PickerCore.CanShiftMonth(BsCalendar.FirstYear, 1, -1, o));
            T.Eq("AD title across years", "Dec 2025–Jan 2026", PickerCore.AdMonthsTitle(2082, 9, new PickerOptions { Language = "en" }));
        }

        private static void Limits()
        {
            var o = new PickerOptions { MinDate = D(2082, 1, 10), MaxDate = D(2082, 3, 20) };
            T.Check("can't go before min month", !PickerCore.CanShiftMonth(2082, 1, -1, o));
            T.Check("can't go after max month", !PickerCore.CanShiftMonth(2082, 3, 1, o));
            T.Check("inside can move", PickerCore.CanShiftMonth(2082, 2, 1, o));
            T.Check("day before min disabled", PickerCore.IsDisabled(D(2082, 1, 9), o));
            T.Check("min itself enabled", !PickerCore.IsDisabled(D(2082, 1, 10), o));
            T.Check("after max disabled", PickerCore.IsDisabled(D(2082, 3, 21), o));
            var s = new CalendarState(o);
            T.Check("ShowMonth outside refused", !s.ShowMonth(2082, 5));
            T.Check("PickDay outside refused", !s.PickDay(D(2082, 1, 5)) && s.Value == null);
            T.Eq("clamp below", D(2082, 1, 10), PickerCore.Clamp(D(2081, 5, 5), o));
            PickerCore.InitialView(new PickerOptions { MinDate = D(2090, 1, 1), TodayOverride = D(2082, 1, 1) }, null, out int y, out int m);
            T.Check("initial view = today clamped to min", y == 2090 && m == 1);
            PickerCore.InitialView(o, D(2082, 2, 2), out y, out m);
            T.Check("initial view = value month", y == 2082 && m == 2);
            var swapped = new PickerOptions { MinDate = D(2083, 1, 1), MaxDate = D(2082, 1, 1) };
            T.Check("min > max swapped", swapped.Min == D(2082, 1, 1) && swapped.Max == D(2083, 1, 1));
            var lists = PickerCore.BuildMonths(2082, o, null, 1);
            T.Check("month list limits", !lists.Items[0].Disabled && !lists.Items[2].Disabled && lists.Items[3].Disabled && !lists.CanPrevious && !lists.CanNext);
        }

        private static void Disabled()
        {
            var o = new PickerOptions { IsDateDisabled = d => d.Weekday == 6 };
            var v = PickerCore.BuildMonth(2082, 1, o, null, null, null, null);
            T.Check("Saturday disabled", v.Cells[6].Disabled && !v.Cells[5].Disabled);
            var s = new CalendarState(o);
            T.Check("disabled day can't be picked", !s.PickDay(D(2082, 1, 6)) && s.Value == null);
            T.Check("enabled day picked", s.PickDay(D(2082, 1, 7)) && s.Value == D(2082, 1, 7));
            var bad = new PickerOptions { IsDateDisabled = d => throw new InvalidOperationException() };
            T.Check("callback exception = disabled", PickerCore.IsDisabled(D(2082, 1, 1), bad));
            var en = new PickerOptions { Language = "en", IsDateDisabled = d => d.Day == 2 };
            var c = PickerCore.BuildMonth(2082, 1, en, null, null, null, null).Cells[2];
            T.Check("accessible name says unavailable", c.AccessibleName.EndsWith(", unavailable"), c.AccessibleName);
            T.Check("typed disabled date rejected", PickerCore.CommitText("2082-01-06", o).Error == CommitError.Disabled);
        }

        private static void Range()
        {
            PickerCore.RangePick(null, null, D(2082, 1, 10), out var s, out var e, out bool done);
            T.Check("first pick = start", s == D(2082, 1, 10) && e == null && !done);
            PickerCore.RangePick(s, e, D(2082, 1, 5), out s, out e, out done);
            T.Check("earlier second pick swaps", s == D(2082, 1, 5) && e == D(2082, 1, 10) && done);
            PickerCore.RangePick(s, e, D(2082, 2, 1), out s, out e, out done);
            T.Check("third pick restarts", s == D(2082, 2, 1) && e == null && !done);
            var o = new PickerOptions { RangeMode = true, Language = "en" };
            var st = new CalendarState(o);
            int commits = 0, changes = 0;
            st.Committed += () => commits++;
            st.RangeChanged += () => changes++;
            st.PickDay(D(2082, 1, 12));
            st.PickDay(D(2082, 1, 8));
            T.Check("state range ordered", st.RangeStart == D(2082, 1, 8) && st.RangeEnd == D(2082, 1, 12));
            T.Eq("committed once (on the end)", 1, commits);
            T.Eq("range changed twice", 2, changes);
            var v = st.BuildMonth();
            int i8 = 1 + 7, i10 = 1 + 9, i12 = 1 + 11;
            T.Check("range flags", v.Cells[i8].RangeStart && v.Cells[i8].Selected && v.Cells[i10].InRange && !v.Cells[i10].Selected && v.Cells[i12].RangeEnd);
            T.Check("range names", v.Cells[i8].AccessibleName.Contains("start of range") && v.Cells[i12].AccessibleName.Contains("end of range"));
            st.SetRange(D(2082, 2, 1), D(2082, 1, 1));
            T.Check("SetRange orders", st.RangeStart == D(2082, 1, 1) && st.RangeEnd == D(2082, 2, 1));
        }

        private static void Typing()
        {
            T.Eq("iso", D(2082, 1, 15), PickerCore.ParseDate("2082-01-15"));
            T.Eq("slashes, 1 digit", D(2082, 1, 5), PickerCore.ParseDate(" 2082/1/5 "));
            T.Eq("dots", D(2082, 1, 5), PickerCore.ParseDate("2082.01.05"));
            T.Eq("devanagari digits", D(2082, 1, 15), PickerCore.ParseDate("२०८२/०१/१५"));
            T.Eq("d MMMM yyyy en", D(2082, 1, 15), PickerCore.ParseDate("15 Baisakh 2082"));
            T.Eq("MMMM d, yyyy", D(2082, 4, 3), PickerCore.ParseDate("Shrawan 3, 2082"));
            T.Eq("nepali name and digits", D(2082, 1, 15), PickerCore.ParseDate("१५ वैशाख २०८२"));
            T.Eq("hindi Kartik", D(2082, 7, 1), PickerCore.ParseDate("१ कार्तिक २०८२"));
            T.Eq("alias", D(2082, 9, 2), PickerCore.ParseDate("2 Paush 2082"));
            T.Eq("displayed text parses back", D(2082, 1, 15), PickerCore.ParseDate(PickerCore.FormatDate(D(2082, 1, 15), null, new PickerOptions())));
            T.Eq("month 13 invalid", (NepaliDate?)null, PickerCore.ParseDate("2082-13-01"));
            T.Eq("day 33 invalid", (NepaliDate?)null, PickerCore.ParseDate("2082-01-33"));
            T.Eq("junk invalid", (NepaliDate?)null, PickerCore.ParseDate("hello"));
            T.Check("range en dash", PickerCore.ParseRange("2082-01-01 – 2082-01-10", out var a, out var b) && a == D(2082, 1, 1) && b == D(2082, 1, 10));
            T.Check("range reversed ordered", PickerCore.ParseRange("2082-01-10 to 2082-01-01", out a, out b) && a == D(2082, 1, 1) && b == D(2082, 1, 10));
            T.Check("range iso slash", PickerCore.ParseRange("2082-01-01/2082-01-05", out a, out b) && b == D(2082, 1, 5));
            T.Check("range nepali", PickerCore.ParseRange("२०८२-०१-०१ देखि २०८२-०१-०५ सम्म", out a, out b) && b == D(2082, 1, 5));
            var o = new PickerOptions();
            T.Check("commit empty clears", PickerCore.CommitText("  ", o).Ok && PickerCore.CommitText("", o).Value == null);
            T.Check("commit invalid", PickerCore.CommitText("2082-99-99", o).Error == CommitError.Invalid);
            T.Eq("error text ne", "सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५", PickerCore.ErrorText(CommitError.Invalid, o));
            var r = PickerCore.CommitText("2082-01-01 - 2082-01-03", new PickerOptions { RangeMode = true });
            T.Check("commit range", r.Ok && r.Start == D(2082, 1, 1) && r.End == D(2082, 1, 3));
        }

        private static void LanguageAndDigits()
        {
            var d = D(2082, 1, 1);
            T.Eq("accessible name en", "Monday, 1 Baisakh 2082", PickerCore.DayName(d, new PickerOptions { Language = "en" }));
            T.Eq("accessible name ne", "सोमबार, १ वैशाख २०८२", PickerCore.DayName(d, new PickerOptions()));
            T.Eq("accessible name hi", "सोमवार, १ वैशाख २०८२", PickerCore.DayName(d, new PickerOptions { Language = "hi" }));
            T.Eq("ne with ASCII digits", "सोमबार, 1 वैशाख 2082", PickerCore.DayName(d, new PickerOptions { DevanagariDigits = false }));
            T.Eq("en with Devanagari digits", "Monday, १ Baisakh २०८२", PickerCore.DayName(d, new PickerOptions { Language = "en", DevanagariDigits = true }));
            T.Eq("default language ne", "ne", new PickerOptions().Language);
            T.Eq("unknown language → ne", "ne", new PickerOptions { Language = "fr" }.Language);
            T.Eq("format ne", "१५ वैशाख २०८२", PickerCore.FormatDate(D(2082, 1, 15), null, new PickerOptions()));
            T.Eq("format en", "15 Baisakh 2082", PickerCore.FormatDate(D(2082, 1, 15), null, new PickerOptions { Language = "en" }));
            T.Eq("custom pattern", "2082-01-15", PickerCore.FormatDate(D(2082, 1, 15), "yyyy-MM-dd", new PickerOptions { Language = "en" }));
            T.Eq("title ne", "वैशाख २०८२", PickerCore.MonthTitle(2082, 1, new PickerOptions()));
            T.Eq("AD title en", "Apr–May 2025", PickerCore.AdMonthsTitle(2082, 1, new PickerOptions { Language = "en" }));
            T.Eq("AD title ne", "अप्रिल–मे २०२५", PickerCore.AdMonthsTitle(2082, 1, new PickerOptions()));
            var v = PickerCore.BuildMonth(2082, 1, new PickerOptions { ShowAdDates = true }, null, null, null, null);
            T.Eq("cell label digits", "१", v.Cells[1].Label);
            T.Eq("AD label (14 April)", "१४", v.Cells[1].AdLabel);
            T.Eq("weekday short ne", "आइत", v.Weekdays[0].Short);
            T.Eq("strings hi today", "आज", PickerStrings.Of("hi").Today);
            T.Eq("strings en placeholder", "Select date", new PickerOptions { Language = "en" }.EffectivePlaceholder);
            T.Eq("range placeholder ne", "मिति अवधि छान्नुहोस्", new PickerOptions { RangeMode = true }.EffectivePlaceholder);
            T.Eq("weekday text", "0,6", PickerCore.WeekdaysToString(PickerCore.ParseWeekdays("0, 6, 9, 6")));
        }

        private static void Keyboard()
        {
            var o = new PickerOptions();
            var d = D(2082, 1, 15);
            T.Eq("right", D(2082, 1, 16), PickerCore.KeyMove(d, PickerKey.Right, false, o));
            T.Eq("up", D(2082, 1, 8), PickerCore.KeyMove(d, PickerKey.Up, false, o));
            T.Eq("page down", D(2082, 2, 15), PickerCore.KeyMove(d, PickerKey.PageDown, false, o));
            T.Eq("shift page up", D(2081, 1, 15), PickerCore.KeyMove(d, PickerKey.PageUp, true, o));
            T.Eq("home (Sunday)", D(2082, 1, 14), PickerCore.KeyMove(d, PickerKey.Home, false, o));
            T.Eq("end (Saturday)", D(2082, 1, 20), PickerCore.KeyMove(d, PickerKey.End, false, o));
            T.Eq("home with Monday first", D(2082, 1, 15), PickerCore.KeyMove(d, PickerKey.Home, false, new PickerOptions { FirstDayOfWeek = 1 }));
            T.Eq("clamped to max", D(2082, 1, 20), PickerCore.KeyMove(d, PickerKey.PageDown, false, new PickerOptions { MaxDate = D(2082, 1, 20) }));
            T.Eq("library start clamps", NepaliDate.MinValue, PickerCore.KeyMove(NepaliDate.MinValue, PickerKey.Left, false, o));
            var s = new CalendarState(new PickerOptions { TodayOverride = D(2081, 12, 28) });
            s.ResetView();
            s.Key(PickerKey.Down, false);
            s.Key(PickerKey.Down, false);
            T.Check("arrow across year end changes month", s.Year == 2082 && s.Month == 1, s.Year + "-" + s.Month);
            T.Check("Enter selects focus", s.Activate() && s.Value == s.Focus);
            T.Check("Escape in days view not handled", !s.Escape());
            s.TitleClicked();
            T.Check("title → months", s.View == PickerView.Months && s.Escape() && s.View == PickerView.Days);
        }

        private static void Lists()
        {
            var o = new PickerOptions();
            var s = new CalendarState(o);
            s.ShowMonth(2082, 5);
            s.TitleClicked();
            s.TitleClicked();
            T.Check("years view", s.View == PickerView.Years && s.YearPage == 2080);
            T.Check("pick year → months", s.PickYear(2090) && s.View == PickerView.Months && s.Year == 2090);
            T.Check("pick month → days", s.PickMonth(3) && s.View == PickerView.Days && s.Year == 2090 && s.Month == 3);
            var years = PickerCore.BuildYears(2080, new PickerOptions { MaxDate = D(2085, 1, 1) }, null, 2082);
            T.Check("year page limits", years.Items.Count == 20 && !years.Items[5].Disabled && years.Items[6].Disabled && !years.CanNext);
            s.ShowMonthList();
            s.Key(PickerKey.Right, false);
            T.Eq("month list arrow", 4, s.GridFocus);
            s.Key(PickerKey.Down, false);
            T.Eq("month list down", 7, s.GridFocus);
        }
    }
}
