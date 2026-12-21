// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Turns the shared picker state (PickerCore / CalendarState) into what the MAUI calendar shows: one model per day
// cell (text, colour role, fill, today ring, range band, accessible name), the month/year chooser items, the header
// and footer. Plain C# (no MAUI types), so it is tested by tests/MauiPickerLogicTests.
using System;
using System.Collections.Generic;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>What the presenter needs from a day decoration (NepaliDayDecoration implements it).</summary>
    internal interface IDayDecoration
    {
        string? Label { get; }
        string? Tooltip { get; }
        bool HasDot { get; }
    }

    /// <summary>Which theme colour a text uses.</summary>
    internal enum CellTextRole { Normal, Weekend, Muted, Disabled, OnPrimary }

    /// <summary>The range band behind a day: none, the full cell, or the half towards the rest of the range.</summary>
    internal enum CellBand { None, Full, RightHalf, LeftHalf }

    internal sealed class DayCellModel
    {
        public NepaliDate? Date;
        public int Row, Column;
        public bool Visible, Enabled;
        public string Label = "", AdLabel = "", DecorationLabel = "", Description = "";
        public CellTextRole TextRole = CellTextRole.Normal;
        public CellTextRole AdTextRole = CellTextRole.Muted;
        /// <summary>Filled circle in the primary colour (selected day, range start or end).</summary>
        public bool Filled;
        public bool TodayRing;
        public CellBand Band;
        public double Opacity = 1;
        public bool Strikethrough;
        public bool HasDot;
        /// <summary>A decoration's own text/background colours may be used (not selected, not disabled).</summary>
        public bool UseDecorationColors;
        public IDayDecoration? Decoration;
    }

    internal sealed class WeekdayModel
    {
        public string Text = "", Description = "";
        public bool Weekend;
    }

    internal sealed class ChooserItemModel
    {
        public int Value;
        public string Label = "", Description = "";
        public bool Enabled, Selected, Current;
        public CellTextRole TextRole;
    }

    internal sealed class CalendarSnapshot
    {
        public PickerView View;
        public string Title = "", AdTitle = "", TitleDescription = "", TitleHint = "";
        public bool TitleTappable;
        public bool CanPrevious, CanNext;
        public string PreviousLabel = "", NextLabel = "";
        public WeekdayModel[] Weekdays = new WeekdayModel[7];
        public DayCellModel[] Days = new DayCellModel[42];
        public int ChooserColumns, ChooserRows;
        public List<ChooserItemModel> ChooserItems = new List<ChooserItemModel>();
        public bool ShowToday, ShowClear, ShowCancel, ShowOk, OkEnabled;
        public string TodayText = "", ClearText = "", CancelText = "", OkText = "";
        public bool ShowFooter => ShowToday || ShowClear || ShowCancel || ShowOk;
        public string CalendarDescription = "";
    }

    internal sealed class CalendarPresenter
    {
        private readonly Dictionary<NepaliDate, IDayDecoration?> _decorations = new Dictionary<NepaliDate, IDayDecoration?>();

        public CalendarPresenter(PickerOptions options)
        {
            Options = options;
            Options.TooltipOf = TooltipOf;
            State = new CalendarState(options);
        }

        public PickerOptions Options { get; }
        public CalendarState State { get; }
        /// <summary>Holidays and events per day; exceptions count as "no decoration".</summary>
        public Func<NepaliDate, IDayDecoration?>? Decorator { get; set; }
        /// <summary>Shown in a popup: adds Cancel (and OK in range mode) to the footer.</summary>
        public bool DialogMode { get; set; }

        /// <summary>The decoration of a day (called once per day per build).</summary>
        public IDayDecoration? DecorationOf(NepaliDate date)
        {
            if (Decorator == null) return null;
            if (_decorations.TryGetValue(date, out var d)) return d;
            try { d = Decorator(date); }
            catch (Exception) { d = null; }
            _decorations[date] = d;
            return d;
        }

        private string? TooltipOf(NepaliDate date) => DecorationOf(date)?.Tooltip;

        public CalendarSnapshot Build()
        {
            _decorations.Clear();
            var s = Options.Strings;
            var state = State;
            var snap = new CalendarSnapshot { View = state.View, Title = state.Title, CalendarDescription = s.Calendar };
            for (int i = 0; i < 7; i++) snap.Weekdays[i] = new WeekdayModel();
            for (int i = 0; i < 42; i++) snap.Days[i] = new DayCellModel { Row = i / 7, Column = i % 7 };

            if (state.View == PickerView.Days)
            {
                var month = state.BuildMonth();
                snap.AdTitle = month.AdTitle;
                for (int i = 0; i < 7; i++)
                {
                    var w = month.Weekdays[i];
                    snap.Weekdays[i] = new WeekdayModel { Text = w.Short, Description = w.Long, Weekend = w.Weekend };
                }
                for (int i = 0; i < 42; i++) snap.Days[i] = MakeCell(month.Cells[i]);
                snap.TitleTappable = true;
                snap.TitleHint = s.ChooseMonth;
                snap.TitleDescription = snap.AdTitle.Length > 0 ? snap.Title + ", " + snap.AdTitle : snap.Title;
                snap.PreviousLabel = s.PreviousMonth;
                snap.NextLabel = s.NextMonth;
            }
            else
            {
                var grid = state.BuildGrid();
                bool months = state.View == PickerView.Months;
                snap.ChooserColumns = grid.Columns;
                snap.ChooserRows = months ? 4 : PickerCore.YearPageSize / PickerCore.YearColumns;
                foreach (var it in grid.Items) snap.ChooserItems.Add(MakeItem(it, months, state.Year));
                snap.TitleTappable = months;
                snap.TitleHint = months ? s.ChooseYear : "";
                snap.TitleDescription = snap.Title;
                snap.PreviousLabel = months ? s.PreviousYear : s.PreviousYears;
                snap.NextLabel = months ? s.NextYear : s.NextYears;
            }
            snap.CanPrevious = state.CanPrevious;
            snap.CanNext = state.CanNext;

            bool range = Options.RangeMode;
            snap.ShowToday = Options.ShowTodayButton;
            snap.ShowClear = Options.ShowClearButton;
            snap.ShowCancel = DialogMode;
            snap.ShowOk = DialogMode && range;
            snap.OkEnabled = DialogSession.CanConfirm(state.RangeStart, state.RangeEnd);
            snap.TodayText = s.Today;
            snap.ClearText = s.Clear;
            snap.CancelText = s.Cancel;
            snap.OkText = s.Ok;
            return snap;
        }

        private DayCellModel MakeCell(DayCell c)
        {
            var m = new DayCellModel { Date = c.Date, Row = c.Row, Column = c.Column };
            if (c.Hidden || c.Date == null) return m;
            m.Visible = true;
            m.Enabled = !c.Disabled;
            m.Label = c.Label;
            m.AdLabel = c.AdLabel;
            m.Description = c.AccessibleName;
            var deco = DecorationOf(c.Date.Value);
            m.Decoration = deco;
            m.DecorationLabel = deco?.Label ?? "";
            m.HasDot = deco != null && deco.HasDot;
            m.Filled = c.Selected;
            m.TodayRing = c.Today;
            m.Band = !c.InRange || (c.RangeStart && c.RangeEnd) ? CellBand.None
                : c.RangeStart ? CellBand.RightHalf
                : c.RangeEnd ? CellBand.LeftHalf
                : CellBand.Full;
            m.TextRole = c.Selected ? CellTextRole.OnPrimary
                : c.Disabled ? CellTextRole.Disabled
                : !c.InMonth ? CellTextRole.Muted
                : c.Weekend ? CellTextRole.Weekend
                : CellTextRole.Normal;
            m.AdTextRole = c.Selected ? CellTextRole.OnPrimary : c.Disabled ? CellTextRole.Disabled : CellTextRole.Muted;
            m.Opacity = !c.InMonth && !c.Selected ? 0.75 : 1.0;
            m.Strikethrough = c.Disabled;
            m.UseDecorationColors = !c.Selected && !c.Disabled;
            return m;
        }

        private ChooserItemModel MakeItem(GridItem it, bool months, int year)
        {
            var s = Options.Strings;
            string desc = months ? it.Label + " " + PickerCore.LocalDigits(year, Options) : it.Label;
            if (it.Selected) desc += ", " + s.Selected;
            if (it.Disabled) desc += ", " + s.Unavailable;
            return new ChooserItemModel
            {
                Value = it.Value,
                Label = it.Label,
                Description = desc,
                Enabled = !it.Disabled,
                Selected = it.Selected,
                Current = it.Current,
                TextRole = it.Selected ? CellTextRole.OnPrimary : it.Disabled ? CellTextRole.Disabled : CellTextRole.Normal,
            };
        }
    }
}
