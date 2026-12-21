// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Shared, UI-free state of one calendar (shown month, list views, keyboard focus, value or range) and its rules.
// The WinForms and WPF calendars only draw it and forward mouse and keys to it.
using System;

namespace IoNepal.NepaliDate.Pickers
{
    internal sealed class CalendarState
    {
        public CalendarState(PickerOptions options)
        {
            Options = options;
            PickerCore.InitialView(options, null, out _year, out _month);
            Focus = PickerCore.InitialFocus(_year, _month, options, null);
        }

        private int _year, _month;

        public PickerOptions Options { get; }
        public int Year => _year;
        public int Month => _month;
        public PickerView View { get; private set; } = PickerView.Days;
        public int YearPage { get; private set; }
        /// <summary>The day with keyboard focus (Days view).</summary>
        public NepaliDate Focus { get; private set; }
        /// <summary>The item with keyboard focus in the Months (month number) or Years (year) view.</summary>
        public int GridFocus { get; private set; }
        public NepaliDate? Value { get; private set; }
        public NepaliDate? RangeStart { get; private set; }
        public NepaliDate? RangeEnd { get; private set; }

        /// <summary>Anything shown changed (redraw).</summary>
        public event Action? Changed;
        /// <summary>The single value changed (old, new).</summary>
        public event Action<NepaliDate?, NepaliDate?>? ValueChanged;
        /// <summary>The range changed.</summary>
        public event Action? RangeChanged;
        /// <summary>The shown month changed (year, month).</summary>
        public event Action<int, int>? MonthChanged;
        /// <summary>A choice was completed by the user: a single date, a full range, Today or Clear (a popup closes).</summary>
        public event Action? Committed;

        private void Redraw() => Changed?.Invoke();

        // ---------------------------------------------------------------- values set by code

        public void SetValue(NepaliDate? value, bool showMonth = true)
        {
            var old = Value;
            if (old == value) return;
            Value = value;
            if (value != null && showMonth) { ShowMonth(value.Value.Year, value.Value.Month); Focus = value.Value; }
            ValueChanged?.Invoke(old, value);
            Redraw();
        }

        public void SetRange(NepaliDate? start, NepaliDate? end, bool showMonth = true)
        {
            PickerCore.OrderRange(ref start, ref end);
            if (start == RangeStart && end == RangeEnd) return;
            RangeStart = start;
            RangeEnd = end;
            if (start != null && showMonth) { ShowMonth(start.Value.Year, start.Value.Month); Focus = start.Value; }
            RangeChanged?.Invoke();
            Redraw();
        }

        /// <summary>Re-reads the options (limits, language, …): keeps the shown month inside the limits.</summary>
        public void OptionsChanged()
        {
            if (!PickerCore.IsMonthInLimits(_year, _month, Options))
            {
                var d = PickerCore.Clamp(NepaliDate.Of(_year, _month, 1), Options);
                ShowMonth(d.Year, d.Month);
            }
            Focus = PickerCore.Clamp(Focus, Options);
            Redraw();
        }

        /// <summary>Shows the month of the value, else today's month clamped to the limits (on opening a popup).</summary>
        public void ResetView()
        {
            View = PickerView.Days;
            NepaliDate? v = Options.RangeMode ? RangeStart : Value;
            PickerCore.InitialView(Options, v, out int y, out int m);
            ShowMonth(y, m);
            Focus = PickerCore.InitialFocus(y, m, Options, v);
            Redraw();
        }

        // ---------------------------------------------------------------- navigation

        /// <summary>Shows a month if any of its days is inside the limits; returns false otherwise.</summary>
        public bool ShowMonth(int year, int month)
        {
            if (!PickerCore.IsMonthInLimits(year, month, Options)) return false;
            if (year == _year && month == _month) return true;
            _year = year;
            _month = month;
            if (Focus.Year != year || Focus.Month != month) Focus = PickerCore.InitialFocus(year, month, Options, null);
            MonthChanged?.Invoke(year, month);
            Redraw();
            return true;
        }

        public bool CanPrevious => View switch
        {
            PickerView.Days => PickerCore.CanShiftMonth(_year, _month, -1, Options),
            PickerView.Months => _year - 1 >= Math.Max(BsCalendar.FirstYear, Options.Min.Year),
            _ => YearPage > Math.Max(BsCalendar.FirstYear, Options.Min.Year),
        };

        public bool CanNext => View switch
        {
            PickerView.Days => PickerCore.CanShiftMonth(_year, _month, 1, Options),
            PickerView.Months => _year + 1 <= Math.Min(BsCalendar.LastYear, Options.Max.Year),
            _ => YearPage + PickerCore.YearPageSize - 1 < Math.Min(BsCalendar.LastYear, Options.Max.Year),
        };

        /// <summary>Previous month, year (Months view) or year page (Years view).</summary>
        public bool Previous() => Step(-1);

        /// <summary>Next month, year (Months view) or year page (Years view).</summary>
        public bool Next() => Step(1);

        private bool Step(int dir)
        {
            if (dir < 0 ? !CanPrevious : !CanNext) return false;
            switch (View)
            {
                case PickerView.Days:
                    PickerCore.ShiftMonth(_year, _month, dir, out int y, out int m);
                    return ShowMonth(y, m);
                case PickerView.Months:
                    _year += dir;
                    MonthChanged?.Invoke(_year, _month);
                    if (!PickerCore.IsMonthInLimits(_year, GridFocus, Options)) GridFocus = FirstEnabledMonth();
                    Redraw();
                    return true;
                default:
                    YearPage += dir * PickerCore.YearPageSize;
                    GridFocus = Math.Max(YearPage, Math.Min(YearPage + PickerCore.YearPageSize - 1, GridFocus + dir * PickerCore.YearPageSize));
                    GridFocus = Math.Max(Math.Max(BsCalendar.FirstYear, Options.Min.Year), Math.Min(Math.Min(BsCalendar.LastYear, Options.Max.Year), GridFocus));
                    Redraw();
                    return true;
            }
        }

        private int FirstEnabledMonth()
        {
            for (int m = 1; m <= 12; m++) if (PickerCore.IsMonthInLimits(_year, m, Options)) return m;
            return 1;
        }

        /// <summary>The title was clicked: Days → Months → Years.</summary>
        public void TitleClicked()
        {
            if (View == PickerView.Days) ShowMonthList();
            else if (View == PickerView.Months) ShowYearList();
        }

        public void ShowMonthList()
        {
            View = PickerView.Months;
            GridFocus = _month;
            Redraw();
        }

        public void ShowYearList()
        {
            View = PickerView.Years;
            YearPage = PickerCore.YearPageStart(_year);
            GridFocus = _year;
            Redraw();
        }

        /// <summary>A month was chosen in the month list: show it (if inside the limits).</summary>
        public bool PickMonth(int month)
        {
            if (!PickerCore.IsMonthInLimits(_year, month, Options)) return false;
            View = PickerView.Days;
            if (!ShowMonth(_year, month)) return false;
            Focus = PickerCore.InitialFocus(_year, month, Options, Options.RangeMode ? RangeStart : Value);
            Redraw();
            return true;
        }

        /// <summary>A year was chosen in the year list: go to its month list.</summary>
        public bool PickYear(int year)
        {
            if (year < Math.Max(BsCalendar.FirstYear, Options.Min.Year) || year > Math.Min(BsCalendar.LastYear, Options.Max.Year)) return false;
            int oldYear = _year;
            _year = year;
            if (oldYear != year) MonthChanged?.Invoke(_year, _month);
            View = PickerView.Months;
            GridFocus = PickerCore.IsMonthInLimits(year, _month, Options) ? _month : FirstEnabledMonth();
            Redraw();
            return true;
        }

        // ---------------------------------------------------------------- choosing

        /// <summary>A day was clicked or chosen with the keyboard. Returns false if it cannot be chosen.</summary>
        public bool PickDay(NepaliDate date)
        {
            if (PickerCore.IsDisabled(date, Options)) return false;
            if (!Options.ShowOtherMonths && (date.Year != _year || date.Month != _month)) return false;
            Focus = date;
            if (date.Year != _year || date.Month != _month) ShowMonth(date.Year, date.Month);
            if (Options.RangeMode)
            {
                PickerCore.RangePick(RangeStart, RangeEnd, date, out var s, out var e, out bool complete);
                RangeStart = s;
                RangeEnd = e;
                RangeChanged?.Invoke();
                Redraw();
                if (complete) Committed?.Invoke();
                return true;
            }
            var old = Value;
            Value = date;
            if (old != date) ValueChanged?.Invoke(old, date);
            Redraw();
            Committed?.Invoke();
            return true;
        }

        /// <summary>The Today button: shows today's month and selects today if it can be chosen.</summary>
        public void PickToday()
        {
            var today = Options.Today;
            View = PickerView.Days;
            if (!PickerCore.IsDisabled(today, Options))
            {
                ShowMonth(today.Year, today.Month);
                if (Options.RangeMode)
                {
                    RangeStart = today; RangeEnd = today;
                    RangeChanged?.Invoke();
                    Focus = today;
                    Redraw();
                    Committed?.Invoke();
                }
                else PickDay(today);
            }
            else
            {
                var c = PickerCore.Clamp(today, Options);
                ShowMonth(c.Year, c.Month);
                Focus = c;
                Redraw();
            }
        }

        /// <summary>The Clear button.</summary>
        public void Clear()
        {
            if (Options.RangeMode)
            {
                if (RangeStart != null || RangeEnd != null) { RangeStart = RangeEnd = null; RangeChanged?.Invoke(); }
            }
            else if (Value != null)
            {
                var old = Value;
                Value = null;
                ValueChanged?.Invoke(old, null);
            }
            Redraw();
            Committed?.Invoke();
        }

        // ---------------------------------------------------------------- keyboard

        /// <summary>A navigation key (arrows, PageUp/PageDown, Home/End). Returns true if handled.</summary>
        public bool Key(PickerKey key, bool shift)
        {
            if (key == PickerKey.None) return false;
            if (View == PickerView.Days)
            {
                var next = PickerCore.KeyMove(Focus, key, shift, Options);
                if (next == null) return false;
                Focus = next.Value;
                if (Focus.Year != _year || Focus.Month != _month)
                {
                    _year = Focus.Year; _month = Focus.Month;
                    MonthChanged?.Invoke(_year, _month);
                }
                Redraw();
                return true;
            }
            if (key == PickerKey.PageUp) return Previous();
            if (key == PickerKey.PageDown) return Next();
            if (View == PickerView.Months)
            {
                int i = PickerCore.GridKeyMove(GridFocus - 1, key, PickerCore.MonthColumns, 12);
                if (i < 0) return false;
                GridFocus = i + 1;
                Redraw();
                return true;
            }
            var years = PickerCore.BuildYears(YearPage, Options, null, _year).Items;
            int idx = years.FindIndex(it => it.Value == GridFocus);
            int j = PickerCore.GridKeyMove(idx < 0 ? 0 : idx, key, PickerCore.YearColumns, years.Count);
            if (j < 0) return false;
            GridFocus = years[j].Value;
            Redraw();
            return true;
        }

        /// <summary>Enter or Space: chooses the focused day, month or year.</summary>
        public bool Activate()
        {
            switch (View)
            {
                case PickerView.Days: return PickDay(Focus);
                case PickerView.Months: return PickMonth(GridFocus);
                default: return PickYear(GridFocus);
            }
        }

        /// <summary>Escape: closes a list view (true) or does nothing (false; a popup then closes).</summary>
        public bool Escape()
        {
            if (View == PickerView.Days) return false;
            View = View == PickerView.Years ? PickerView.Months : PickerView.Days;
            if (View == PickerView.Months) GridFocus = _month;
            Redraw();
            return true;
        }

        // ---------------------------------------------------------------- what to draw

        public MonthView BuildMonth() =>
            PickerCore.BuildMonth(_year, _month, Options, Value, RangeStart, RangeEnd, Focus);

        public GridView BuildGrid() => View == PickerView.Months
            ? PickerCore.BuildMonths(_year, Options, Options.RangeMode ? RangeStart : Value, _month)
            : PickerCore.BuildYears(YearPage, Options, Options.RangeMode ? RangeStart : Value, _year);

        /// <summary>Title of the current view.</summary>
        public string Title => View == PickerView.Days ? PickerCore.MonthTitle(_year, _month, Options) : BuildGrid().Title;
    }
}
