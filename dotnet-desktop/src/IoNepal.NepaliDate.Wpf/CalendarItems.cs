// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Wpf
{
    /// <summary>One day cell of a <see cref="NepaliCalendar"/> (the data context of a <see cref="NepaliCalendarDayButton"/>).</summary>
    public sealed class NepaliCalendarDay : INotifyPropertyChanged
    {
        internal NepaliCalendarDay() { }

        /// <summary>The date (null only outside the library's range).</summary>
        public NepaliDate? Date { get; private set; }
        /// <summary>Day number in the calendar's digits.</summary>
        public string Label { get; private set; } = "";
        /// <summary>AD day number (when ShowAdDates is on).</summary>
        public string AdLabel { get; private set; } = "";
        /// <summary>Accessible name, e.g. "Monday, 1 Baisakh 2082".</summary>
        public string AccessibleName { get; private set; } = "";
        /// <summary>Not shown (another month's day with ShowOtherMonths off).</summary>
        public bool IsHidden { get; private set; }
        /// <summary>A day of the shown month.</summary>
        public bool IsInMonth { get; private set; }
        /// <summary>A day of the previous or next month.</summary>
        public bool IsOtherMonth => !IsInMonth && !IsHidden;
        /// <summary>Today.</summary>
        public bool IsToday { get; private set; }
        /// <summary>The selected day, or an end of the range.</summary>
        public bool IsSelected { get; private set; }
        /// <summary>Inside the range but not one of its ends.</summary>
        public bool IsInRangeMiddle { get; private set; }
        /// <summary>Start of a range with an end.</summary>
        public bool IsRangeStartBand { get; private set; }
        /// <summary>End of a range with a start.</summary>
        public bool IsRangeEndBand { get; private set; }
        /// <summary>Cannot be chosen.</summary>
        public bool IsDisabled { get; private set; }
        /// <summary>A weekend (holiday) day.</summary>
        public bool IsWeekend { get; private set; }
        /// <summary>The day with keyboard focus.</summary>
        public bool IsFocusTarget { get; private set; }
        /// <summary>Decoration label.</summary>
        public string? DecorationLabel { get; private set; }
        /// <summary>Decoration dot.</summary>
        public Brush? DotBrush { get; private set; }
        /// <summary>Decoration text colour.</summary>
        public Brush? DecorationForeground { get; private set; }
        /// <summary>True when the decoration sets the text colour.</summary>
        public bool HasDecorationForeground => DecorationForeground != null;
        /// <summary>Decoration background.</summary>
        public Brush? DecorationBackground { get; private set; }
        /// <summary>Decoration tooltip.</summary>
        public string? ToolTip { get; private set; }
        /// <summary>Collapsed when there is no dot.</summary>
        public Visibility DotVisibility => DotBrush == null ? Visibility.Collapsed : Visibility.Visible;
        /// <summary>Collapsed when hidden.</summary>
        public Visibility Visibility => IsHidden || Date == null ? Visibility.Hidden : Visibility.Visible;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        internal void Update(DayCell c, NepaliDayDecoration? deco, bool range)
        {
            Date = c.Date;
            Label = c.Label;
            AdLabel = c.AdLabel;
            AccessibleName = c.AccessibleName;
            IsHidden = c.Hidden || c.Date == null;
            IsInMonth = c.InMonth;
            IsToday = c.Today;
            IsSelected = c.Selected;
            bool full = range && c.InRange && !(c.RangeStart && c.RangeEnd);
            IsInRangeMiddle = full && !c.RangeStart && !c.RangeEnd;
            IsRangeStartBand = full && c.RangeStart;
            IsRangeEndBand = full && c.RangeEnd;
            IsDisabled = c.Disabled;
            IsWeekend = c.Weekend;
            IsFocusTarget = c.Focused;
            DecorationLabel = deco?.Label;
            DotBrush = deco?.DotBrush;
            DecorationForeground = deco?.Foreground;
            DecorationBackground = deco?.Background;
            ToolTip = string.IsNullOrEmpty(deco?.Tooltip) ? null : deco!.Tooltip;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        }
    }

    /// <summary>A weekday header of a <see cref="NepaliCalendar"/>.</summary>
    public sealed class NepaliCalendarWeekday
    {
        internal NepaliCalendarWeekday(WeekdayHeader h) { Weekday = h.Weekday; ShortName = h.Short; Name = h.Long; IsWeekend = h.Weekend; }
        /// <summary>0 = Sunday … 6 = Saturday.</summary>
        public int Weekday { get; }
        /// <summary>Short name.</summary>
        public string ShortName { get; }
        /// <summary>Full name.</summary>
        public string Name { get; }
        /// <summary>A weekend day.</summary>
        public bool IsWeekend { get; }
    }

    /// <summary>A month or a year in the month/year lists of a <see cref="NepaliCalendar"/>.</summary>
    public sealed class NepaliCalendarListItem
    {
        internal NepaliCalendarListItem(GridItem it, string accessibleName, bool focus)
        {
            Value = it.Value; Label = it.Label; IsDisabled = it.Disabled; IsSelected = it.Selected; IsCurrent = it.Current;
            AccessibleName = accessibleName; IsFocusTarget = focus;
        }
        /// <summary>Month (1–12) or year.</summary>
        public int Value { get; }
        /// <summary>Label in the calendar's language and digits.</summary>
        public string Label { get; }
        /// <summary>Accessible name.</summary>
        public string AccessibleName { get; }
        /// <summary>Outside MinDate–MaxDate.</summary>
        public bool IsDisabled { get; }
        /// <summary>Holds the value.</summary>
        public bool IsSelected { get; }
        /// <summary>The month or year now shown.</summary>
        public bool IsCurrent { get; }
        /// <summary>Has keyboard focus.</summary>
        public bool IsFocusTarget { get; }
    }

    /// <summary>The button of one day; its UI Automation name is the day's accessible name.</summary>
    public class NepaliCalendarDayButton : Button
    {
        static NepaliCalendarDayButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NepaliCalendarDayButton), new FrameworkPropertyMetadata(typeof(NepaliCalendarDayButton)));
        }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new DayButtonAutomationPeer(this);

        private sealed class DayButtonAutomationPeer : ButtonAutomationPeer
        {
            public DayButtonAutomationPeer(Button owner) : base(owner) { }

            private NepaliCalendarDay? Day => (Owner as FrameworkElement)?.DataContext as NepaliCalendarDay;

            protected override string GetNameCore() => Day?.AccessibleName ?? base.GetNameCore();
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;
            protected override string GetClassNameCore() => nameof(NepaliCalendarDayButton);
            protected override bool IsEnabledCore() => Day == null ? base.IsEnabledCore() : !Day.IsDisabled && !Day.IsHidden;
            protected override bool IsOffscreenCore() => Day == null || Day.IsHidden || base.IsOffscreenCore();
        }
    }

    /// <summary>The button of a month or year in the list views; its UI Automation name is the item's accessible name.</summary>
    public class NepaliCalendarListButton : Button
    {
        static NepaliCalendarListButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NepaliCalendarListButton), new FrameworkPropertyMetadata(typeof(NepaliCalendarListButton)));
        }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new ListButtonAutomationPeer(this);

        private sealed class ListButtonAutomationPeer : ButtonAutomationPeer
        {
            public ListButtonAutomationPeer(Button owner) : base(owner) { }
            private NepaliCalendarListItem? Item => (Owner as FrameworkElement)?.DataContext as NepaliCalendarListItem;
            protected override string GetNameCore() => Item?.AccessibleName ?? base.GetNameCore();
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
            protected override bool IsEnabledCore() => Item == null ? base.IsEnabledCore() : !Item.IsDisabled;
        }
    }
}
