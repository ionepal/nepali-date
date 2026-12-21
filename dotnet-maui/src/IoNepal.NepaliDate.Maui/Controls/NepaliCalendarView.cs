// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The inline Bikram Sambat calendar: header (previous, title → month list → year list, next), weekday row,
// 6 × 7 day cells, footer (Today, Clear; Cancel/OK in the popup). Built from standard MAUI views; all rules come
// from the shared picker core through CalendarPresenter.
using System;
using System.Collections.Generic;
using IoNepal.NepaliDate.Pickers;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MauiCornerRadius = Microsoft.Maui.CornerRadius;
using Shapes = Microsoft.Maui.Controls.Shapes;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>An always-visible Bikram Sambat calendar (single date or range).</summary>
    public class NepaliCalendarView : NepaliPickerBase
    {
        private readonly CalendarPresenter _presenter;
        private readonly Border _card;
        private readonly VerticalStackLayout _root;
        private readonly Border _headerBox;
        private readonly Button _prev, _next;
        private readonly VerticalStackLayout _titleBox;
        private readonly Label _title, _adTitle;
        private readonly Grid _weekdayGrid;
        private readonly Label[] _weekdays = new Label[7];
        private readonly Grid _dayGrid;
        private readonly DayCellView[] _cells = new DayCellView[42];
        private readonly Grid _chooser;
        private readonly List<ChooserItemView> _items = new List<ChooserItemView>();
        private readonly BoxView _footerLine;
        private readonly Grid _footer;
        private readonly Button _today, _clear, _cancel, _ok;
        private ResolvedTheme _theme;
        private double _laidOutCell = -1;
        private int _chooserColumns = -1;

        /// <summary>The shown month changed (navigation, choosing a month or year, choosing a day of another month).</summary>
        public event EventHandler<NepaliMonthChangedEventArgs>? MonthChanged;

        internal event EventHandler? CancelRequested;
        internal event EventHandler? OkRequested;

        /// <summary>Creates the calendar.</summary>
        public NepaliCalendarView()
        {
            _presenter = new CalendarPresenter(Options);
            var st = _presenter.State;
            _theme = ResolveTheme();

            // header
            _prev = NavButton("‹", () => st.Previous());
            _next = NavButton("›", () => st.Next());
            _title = ViewKit.Text(15);
            _title.FontAttributes = FontAttributes.Bold;
            _adTitle = ViewKit.Text(11);
            _titleBox = new VerticalStackLayout { Spacing = 0, HorizontalOptions = LayoutOptions.Fill, VerticalOptions = LayoutOptions.Center, Padding = new Thickness(4, 2) };
            _titleBox.Add(_title);
            _titleBox.Add(_adTitle);
            AutomationProperties.SetIsInAccessibleTree(_titleBox, true);
            SemanticProperties.SetHeadingLevel(_titleBox, SemanticHeadingLevel.Level2);
            var titleTap = new TapGestureRecognizer();
            titleTap.Tapped += (s, e) => st.TitleClicked();
            _titleBox.GestureRecognizers.Add(titleTap);
            var header = new Grid { ColumnSpacing = 2, Padding = new Thickness(2) };
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.Add(_prev, 0, 0);
            header.Add(_titleBox, 1, 0);
            header.Add(_next, 2, 0);
            _headerBox = new Border { Content = header, StrokeThickness = 0, Padding = new Thickness(0) };

            // weekdays and days
            _weekdayGrid = new Grid { ColumnSpacing = 0, RowSpacing = 0, HorizontalOptions = LayoutOptions.Center };
            for (int i = 0; i < 7; i++)
            {
                _weekdays[i] = ViewKit.Text(11);
                _weekdays[i].FontAttributes = FontAttributes.Bold;
                AutomationProperties.SetIsInAccessibleTree(_weekdays[i], true);
                _weekdayGrid.Add(_weekdays[i], i, 0);
            }
            _dayGrid = new Grid { ColumnSpacing = 0, RowSpacing = 0, HorizontalOptions = LayoutOptions.Center };
            for (int i = 0; i < 42; i++)
            {
                _cells[i] = new DayCellView(OnDayTapped);
                _dayGrid.Add(_cells[i], i % 7, i / 7);
            }
            _chooser = new Grid { ColumnSpacing = 6, RowSpacing = 6, HorizontalOptions = LayoutOptions.Center, IsVisible = false, Padding = new Thickness(0, 4) };

            // footer
            _today = FooterButton(() => st.PickToday());
            _clear = FooterButton(() => st.Clear());
            _cancel = FooterButton(() => CancelRequested?.Invoke(this, EventArgs.Empty));
            _ok = FooterButton(() => OkRequested?.Invoke(this, EventArgs.Empty));
            _footer = new Grid { ColumnSpacing = 6 };
            _footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            _footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _footer.Add(_today, 0, 0);
            _footer.Add(_clear, 1, 0);
            _footer.Add(_cancel, 3, 0);
            _footer.Add(_ok, 4, 0);
            _footerLine = new BoxView { HeightRequest = 1, HorizontalOptions = LayoutOptions.Fill };
            AutomationProperties.SetIsInAccessibleTree(_footerLine, false);

            _root = new VerticalStackLayout { Spacing = 6 };
            _root.Add(_headerBox);
            _root.Add(_weekdayGrid);
            _root.Add(_dayGrid);
            _root.Add(_chooser);
            _root.Add(_footerLine);
            _root.Add(_footer);
            _card = new Border
            {
                Content = _root,
                Padding = new Thickness(8),
                StrokeThickness = 1,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Start,
            };
            Content = _card;

            st.Changed += Render;
            st.ValueChanged += OnStateValueChanged;
            st.RangeChanged += OnStateRangeChanged;
            st.MonthChanged += (y, m) => MonthChanged?.Invoke(this, new NepaliMonthChangedEventArgs(y, m));
            ApplyTheme();
        }

        // ---------------------------------------------------------------- public reading and actions

        /// <summary>BS year of the shown month.</summary>
        public int DisplayYear => _presenter.State.Year;

        /// <summary>The shown month, 1 = Baisakh.</summary>
        public int DisplayMonth => _presenter.State.Month;

        /// <summary>Shows a month (if any of its days is inside the limits). Returns false otherwise.</summary>
        public bool ShowMonth(int year, int month) => _presenter.State.ShowMonth(year, month);

        /// <summary>Shows the month of the value, else today's month (clamped to the limits).</summary>
        public void ShowSelectedOrToday() => _presenter.State.ResetView();

        /// <summary>Shows the 12 months of the shown year (as a tap on the title does).</summary>
        public void ShowMonthChooser() => _presenter.State.ShowMonthList();

        /// <summary>Shows the page of 20 years around the shown year.</summary>
        public void ShowYearChooser() => _presenter.State.ShowYearList();

        internal CalendarState State => _presenter.State;

        internal bool DialogMode
        {
            get => _presenter.DialogMode;
            set { _presenter.DialogMode = value; Render(); }
        }

        /// <summary>Back button in the popup: leaves the month/year list first. True if handled.</summary>
        internal bool HandleBack() => _presenter.State.Escape();

        internal void SetCardShadow()
        {
            _card.Shadow = new Shadow { Brush = new SolidColorBrush(Colors.Black), Opacity = 0.28f, Radius = 18, Offset = new Point(0, 6) };
        }

        // ---------------------------------------------------------------- base hooks

        internal override void OnSettingsChanged()
        {
            var deco = DayDecorator;
            _presenter.Decorator = deco == null ? null : d => deco(d);
            _presenter.State.OptionsChanged();   // redraws
        }

        internal override void OnThemeChanged() => ApplyTheme();

        internal override void OnValuePropertyChanged()
        {
            if (SyncingValue) return;
            _presenter.State.SetValue(SelectedDate);
        }

        internal override void OnRangePropertyChanged() => _presenter.State.SetRange(RangeStart, RangeEnd);

        private void OnStateValueChanged(NepaliDate? oldValue, NepaliDate? newValue)
        {
            if (SelectedDate == newValue) return;
            SyncingValue = true;
            try { SelectedDate = newValue; }
            finally { SyncingValue = false; }
        }

        private void OnStateRangeChanged()
        {
            var st = _presenter.State;
            SetRangeValues(st.RangeStart, st.RangeEnd);
        }

        // ---------------------------------------------------------------- input

        private void OnDayTapped(DayCellView cell)
        {
            if (!IsEnabled || !cell.CanPick || cell.Date == null) return;
            _presenter.State.PickDay(cell.Date.Value);
        }

        private void OnItemTapped(ChooserItemView item)
        {
            if (!IsEnabled || !item.CanPick) return;
            var st = _presenter.State;
            if (st.View == PickerView.Months) st.PickMonth(item.Value);
            else if (st.View == PickerView.Years) st.PickYear(item.Value);
        }

        private Button NavButton(string glyph, Action action)
        {
            var b = new Button
            {
                Text = glyph,
                Padding = new Thickness(0),
                BorderWidth = 0,
                BackgroundColor = Colors.Transparent,
                FontAttributes = FontAttributes.Bold,
            };
            b.Clicked += (s, e) => { if (IsEnabled) action(); };
            return b;
        }

        private Button FooterButton(Action action)
        {
            var b = new Button { Padding = new Thickness(12, 4), BorderWidth = 1, MinimumHeightRequest = 36 };
            b.Clicked += (s, e) => { if (IsEnabled) action(); };
            return b;
        }

        // ---------------------------------------------------------------- drawing

        private void ApplyTheme()
        {
            var t = _theme = ResolveTheme();
            double cell = t.CellSize;
            _card.Background = t.SurfaceBrush;
            _card.Stroke = t.BorderBrush;
            _card.StrokeShape = new Shapes.RoundRectangle { CornerRadius = new MauiCornerRadius(t.CornerRadius) };
            _headerBox.Background = t.HeaderBrush;
            _headerBox.StrokeShape = new Shapes.RoundRectangle { CornerRadius = new MauiCornerRadius(t.CornerRadius * 0.67) };
            _footerLine.Color = t.Border;
            _root.WidthRequest = Metrics.GridWidth(cell);

            double nav = Math.Max(36, Math.Min(44, cell));
            foreach (var b in new[] { _prev, _next })
            {
                b.WidthRequest = nav;
                b.HeightRequest = nav;
                b.MinimumWidthRequest = nav;
                b.MinimumHeightRequest = nav;
                b.CornerRadius = (int)(nav / 2);
                ViewKit.Font(b, t, t.FontSize * 1.5);
            }
            ViewKit.Font(_title, t, t.FontSize * 1.08);
            _title.TextColor = t.Text;
            ViewKit.Font(_adTitle, t, Metrics.AdFont(t.FontSize) + 1);
            _adTitle.TextColor = t.Muted;

            foreach (var b in new[] { _today, _clear, _cancel, _ok })
            {
                ViewKit.Font(b, t, t.FontSize * 0.95);
                b.CornerRadius = (int)Math.Round(t.CornerRadius * 0.5);
                b.BorderColor = b == _ok ? t.Primary : t.Border;
                b.BackgroundColor = b == _ok ? t.Primary : Colors.Transparent;
                b.TextColor = b == _ok ? t.OnPrimary : t.Primary;
            }

            if (cell != _laidOutCell)
            {
                _laidOutCell = cell;
                _weekdayGrid.ColumnDefinitions.Clear();
                _weekdayGrid.RowDefinitions.Clear();
                _dayGrid.ColumnDefinitions.Clear();
                _dayGrid.RowDefinitions.Clear();
                for (int c = 0; c < 7; c++)
                {
                    _weekdayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cell) });
                    _dayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cell) });
                }
                _weekdayGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Metrics.WeekdayRow(cell)) });
                for (int r = 0; r < 6; r++) _dayGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(cell) });
                _chooser.WidthRequest = Metrics.GridWidth(cell);
                _chooser.HeightRequest = Metrics.DaysHeight(cell) + 6;   // the day area plus the stack spacing between the two grids
            }
            Render();
        }

        private void Render()
        {
            var t = _theme;
            var s = _presenter.Build();
            bool days = s.View == PickerView.Days;

            _title.Text = s.Title;
            _adTitle.Text = s.AdTitle;
            _adTitle.IsVisible = s.AdTitle.Length > 0;
            SemanticProperties.SetDescription(_titleBox, s.TitleDescription);
            SemanticProperties.SetHint(_titleBox, s.TitleHint);

            _prev.IsEnabled = s.CanPrevious;
            _next.IsEnabled = s.CanNext;
            _prev.TextColor = s.CanPrevious ? t.Text : t.Disabled;
            _next.TextColor = s.CanNext ? t.Text : t.Disabled;
            SemanticProperties.SetDescription(_prev, s.PreviousLabel);
            SemanticProperties.SetDescription(_next, s.NextLabel);

            _weekdayGrid.IsVisible = days;
            _dayGrid.IsVisible = days;
            _chooser.IsVisible = !days;
            if (days)
            {
                for (int i = 0; i < 7; i++)
                {
                    var w = s.Weekdays[i];
                    _weekdays[i].Text = w.Text;
                    _weekdays[i].TextColor = w.Weekend ? t.Weekend : t.Muted;
                    ViewKit.Font(_weekdays[i], t, t.FontSize * 0.8);
                    SemanticProperties.SetDescription(_weekdays[i], w.Description);
                }
                for (int i = 0; i < 42; i++) _cells[i].Update(s.Days[i], t);
            }
            else RenderChooser(s, t);

            _today.Text = s.TodayText;
            _clear.Text = s.ClearText;
            _cancel.Text = s.CancelText;
            _ok.Text = s.OkText;
            _today.IsVisible = s.ShowToday;
            _clear.IsVisible = s.ShowClear;
            _cancel.IsVisible = s.ShowCancel;
            _ok.IsVisible = s.ShowOk;
            _ok.IsEnabled = s.OkEnabled;
            _ok.Opacity = s.OkEnabled ? 1 : 0.5;
            _footer.IsVisible = s.ShowFooter;
            _footerLine.IsVisible = s.ShowFooter;
        }

        private void RenderChooser(CalendarSnapshot s, ResolvedTheme t)
        {
            if (_chooserColumns != s.ChooserColumns)
            {
                _chooserColumns = s.ChooserColumns;
                _chooser.ColumnDefinitions.Clear();
                _chooser.RowDefinitions.Clear();
                for (int c = 0; c < s.ChooserColumns; c++) _chooser.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
                for (int r = 0; r < s.ChooserRows; r++) _chooser.RowDefinitions.Add(new RowDefinition { Height = GridLength.Star });
            }
            while (_items.Count < s.ChooserItems.Count)
            {
                var item = new ChooserItemView(OnItemTapped);
                _items.Add(item);
                _chooser.Add(item);
            }
            for (int i = 0; i < _items.Count; i++)
            {
                var view = _items[i];
                if (i >= s.ChooserItems.Count) { view.IsVisible = false; continue; }
                view.IsVisible = true;
                Grid.SetColumn(view, i % s.ChooserColumns);
                Grid.SetRow(view, i / s.ChooserColumns);
                view.Update(s.ChooserItems[i], t);
            }
        }
    }
}
