// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.WinForms
{
    /// <summary>
    /// An always-visible Bikram Sambat month calendar (owner-drawn, DPI-aware, keyboard and screen-reader
    /// accessible). Click the title for the month list, click again for the year list. Every date follows
    /// Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the Surya Siddhanta.
    /// </summary>
    [ToolboxItem(true)]
    [Description("Bikram Sambat (Nepali) month calendar by ionepal.")]
    public class NepaliMonthCalendar : NepaliDateControlBase
    {
        private readonly ToolTip _toolTip = new ToolTip();
        private string? _toolTipText;
        private Hit _hover;
        private Font? _titleFont, _smallFont, _weekFont, _boldFont;

        /// <summary>Creates a calendar.</summary>
        public NepaliMonthCalendar() : base() { Init(); }

        internal NepaliMonthCalendar(PickerSettings settings, CalendarState state) : base(settings, state)
        {
            InPopup = true;
            Init();
        }

        private void Init()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            TabStop = true;
            base.AutoSize = true;
            State.Changed += OnStateChanged;
            State.Committed += OnStateCommitted;
            Size = GetPreferredSize(Size.Empty);
            AccessibleRole = AccessibleRole.Table;
        }

        /// <summary>True for the calendar inside a <see cref="NepaliDatePicker"/> drop-down.</summary>
        internal bool InPopup { get; }

        /// <summary>The user finished a choice (a date, a full range, Today or Clear).</summary>
        internal event EventHandler? Committed;

        /// <summary>Escape was pressed in the month view (a drop-down closes).</summary>
        internal event EventHandler? EscapePressed;

        /// <summary>The view now shown: days, month list or year list.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string CurrentView => State.View.ToString();

        /// <summary>The calendar sizes itself from <see cref="NepaliDateControlBase.CellSize"/>, the font and the DPI.</summary>
        [Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DefaultValue(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override bool AutoSize
        {
            get => base.AutoSize;
            set { base.AutoSize = value; if (value) Size = GetPreferredSize(Size.Empty); }
        }

        private void OnStateChanged()
        {
            if (_hover.Kind != HitKind.None) _hover = default;
            Invalidate();
            if (Focused && State.View == PickerView.Days)
            {
                int idx = AccessibleIndexOfFocus();
                if (idx >= 0 && IsHandleCreated) AccessibilityNotifyClients(AccessibleEvents.Focus, idx);
            }
        }

        private void OnStateCommitted() => Committed?.Invoke(this, EventArgs.Empty);

        internal override void OnSettingsChanged(bool layout)
        {
            DisposeFonts();
            if (layout && AutoSize) Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnFontChanged(EventArgs e)
        {
            DisposeFonts();
            base.OnFontChanged(e);
            if (AutoSize) Size = GetPreferredSize(Size.Empty);
        }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            DisposeFonts();
            if (AutoSize) Size = GetPreferredSize(Size.Empty);
            Invalidate();
        }

        private void DisposeFonts()
        {
            _titleFont?.Dispose(); _smallFont?.Dispose(); _weekFont?.Dispose(); _boldFont?.Dispose();
            _titleFont = _smallFont = _weekFont = _boldFont = null;
        }

        private Font TitleFont => _titleFont ??= new Font(Font.FontFamily, Font.Size * 1.12f, FontStyle.Bold, Font.Unit);
        private Font BoldFont => _boldFont ??= new Font(Font.FontFamily, Font.Size, FontStyle.Bold, Font.Unit);
        private Font SmallFont => _smallFont ??= new Font(Font.FontFamily, Math.Max(6f, Font.Size * 0.7f), FontStyle.Regular, Font.Unit);
        private Font WeekFont => _weekFont ??= new Font(Font.FontFamily, Font.Size * 0.88f, FontStyle.Regular, Font.Unit);

        // ================================================================ layout

        private sealed class CalLayout
        {
            public float S;
            public int Pad, Cell, HeaderH, Gap, WeekH, FooterH, Width, Height;
            public Rectangle Header, Prev, Next, Title, AdTitle, WeekRow, Grid, ListArea, Footer, TodayButton, ClearButton;
        }

        private CalLayout MakeLayout()
        {
            float s = ScaleFactor;
            var o = Settings.Options;
            var L = new CalLayout { S = s };
            L.Pad = (int)Math.Round(8 * s);
            L.Cell = (int)Math.Round(Settings.CellSize * s);
            int textH = TextRenderer.MeasureText("Ag", TitleFont).Height;
            int smallH = TextRenderer.MeasureText("Ag", SmallFont).Height;
            L.HeaderH = Math.Max((int)Math.Round(40 * s), textH + (int)(12 * s)) + (o.ShowAdDates ? smallH : 0);
            L.Gap = (int)Math.Round(4 * s);
            L.WeekH = Math.Max((int)Math.Round(28 * s), TextRenderer.MeasureText("Ag", WeekFont).Height + (int)(6 * s));
            bool footer = o.ShowTodayButton || o.ShowClearButton;
            L.FooterH = footer ? Math.Max((int)Math.Round(40 * s), TextRenderer.MeasureText("Ag", BoldFont).Height + (int)(14 * s)) : 0;
            L.Width = 2 * L.Pad + 7 * L.Cell;
            L.Height = L.Pad + L.HeaderH + L.Gap + L.WeekH + 6 * L.Cell + L.FooterH + L.Pad;

            L.Header = new Rectangle(0, 0, L.Width, L.Pad + L.HeaderH);
            int btn = Math.Min((int)Math.Round(32 * s), L.HeaderH);
            int btnY = L.Pad + (L.HeaderH - btn) / 2;
            L.Prev = new Rectangle(L.Pad, btnY, btn, btn);
            L.Next = new Rectangle(L.Width - L.Pad - btn, btnY, btn, btn);
            int titleX = L.Prev.Right + L.Gap, titleW = L.Next.Left - L.Gap - titleX;
            if (o.ShowAdDates)
            {
                int mainH = L.HeaderH - smallH;
                L.Title = new Rectangle(titleX, L.Pad, titleW, mainH);
                L.AdTitle = new Rectangle(titleX, L.Pad + mainH - (int)(4 * s), titleW, smallH);
            }
            else L.Title = new Rectangle(titleX, L.Pad, titleW, L.HeaderH);
            int top = L.Pad + L.HeaderH + L.Gap;
            L.WeekRow = new Rectangle(L.Pad, top, 7 * L.Cell, L.WeekH);
            L.Grid = new Rectangle(L.Pad, top + L.WeekH, 7 * L.Cell, 6 * L.Cell);
            L.ListArea = new Rectangle(L.Pad, top, 7 * L.Cell, L.WeekH + 6 * L.Cell);
            L.Footer = new Rectangle(L.Pad, L.Grid.Bottom, 7 * L.Cell, L.FooterH);
            if (footer)
            {
                int bw = (7 * L.Cell) / 2 - L.Gap, bh = L.FooterH - (int)(8 * s);
                int by = L.Footer.Top + (L.FooterH - bh) / 2;
                if (o.ShowTodayButton && o.ShowClearButton)
                {
                    L.TodayButton = new Rectangle(L.Pad, by, bw, bh);
                    L.ClearButton = new Rectangle(L.Footer.Right - bw, by, bw, bh);
                }
                else if (o.ShowTodayButton) L.TodayButton = new Rectangle(L.Pad + (7 * L.Cell - bw) / 2, by, bw, bh);
                else L.ClearButton = new Rectangle(L.Pad + (7 * L.Cell - bw) / 2, by, bw, bh);
            }
            return L;
        }

        private Rectangle CellRect(CalLayout L, int index) =>
            new Rectangle(L.Grid.Left + (index % 7) * L.Cell, L.Grid.Top + (index / 7) * L.Cell, L.Cell, L.Cell);

        private static Rectangle ListItemRect(CalLayout L, int index, int columns, int count)
        {
            int rows = (count + columns - 1) / columns;
            int w = L.ListArea.Width / columns, h = L.ListArea.Height / Math.Max(rows, 1);
            int inset = (int)Math.Round(4 * L.S);
            var r = new Rectangle(L.ListArea.Left + (index % columns) * w, L.ListArea.Top + (index / columns) * h, w, h);
            r.Inflate(-inset, -inset);
            return r;
        }

        /// <inheritdoc/>
        public override Size GetPreferredSize(Size proposedSize)
        {
            var L = MakeLayout();
            return new Size(L.Width, L.Height);
        }

        /// <inheritdoc/>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (AutoSize)
            {
                var p = GetPreferredSize(Size.Empty);
                width = p.Width;
                height = p.Height;
            }
            base.SetBoundsCore(x, y, width, height, specified);
        }

        // ================================================================ hit testing

        internal enum HitKind { None, Previous, Next, Title, Day, ListItem, Today, Clear }

        internal struct Hit : IEquatable<Hit>
        {
            public HitKind Kind;
            public int Value;          // JDN of a day, month or year of a list item
            public bool Equals(Hit other) => Kind == other.Kind && Value == other.Value;
        }

        private Hit HitTest(Point p)
        {
            var L = MakeLayout();
            if (L.Prev.Contains(p)) return new Hit { Kind = HitKind.Previous };
            if (L.Next.Contains(p)) return new Hit { Kind = HitKind.Next };
            if (L.Title.Contains(p) || (!L.AdTitle.IsEmpty && L.AdTitle.Contains(p))) return new Hit { Kind = HitKind.Title };
            if (!L.TodayButton.IsEmpty && L.TodayButton.Contains(p)) return new Hit { Kind = HitKind.Today };
            if (!L.ClearButton.IsEmpty && L.ClearButton.Contains(p)) return new Hit { Kind = HitKind.Clear };
            if (State.View == PickerView.Days)
            {
                if (!L.Grid.Contains(p)) return default;
                int col = (p.X - L.Grid.Left) / L.Cell, row = (p.Y - L.Grid.Top) / L.Cell;
                var cell = State.BuildMonth().Cells[Math.Min(5, row) * 7 + Math.Min(6, col)];
                if (cell.Date == null || cell.Hidden) return default;
                return new Hit { Kind = HitKind.Day, Value = cell.Date.Value.ToJdn() };
            }
            var g = State.BuildGrid();
            for (int i = 0; i < g.Items.Count; i++)
                if (ListItemRect(L, i, g.Columns, g.Items.Count).Contains(p)) return new Hit { Kind = HitKind.ListItem, Value = g.Items[i].Value };
            return default;
        }

        private void Activate(Hit hit)
        {
            switch (hit.Kind)
            {
                case HitKind.Previous: State.Previous(); break;
                case HitKind.Next: State.Next(); break;
                case HitKind.Title: State.TitleClicked(); break;
                case HitKind.Today: State.PickToday(); break;
                case HitKind.Clear: State.Clear(); break;
                case HitKind.Day: State.PickDay(NepaliDate.FromJdn(hit.Value)); break;
                case HitKind.ListItem:
                    if (State.View == PickerView.Months) State.PickMonth(hit.Value); else State.PickYear(hit.Value);
                    break;
            }
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            if (!InPopup && CanFocus) Focus();
            Activate(HitTest(e.Location));
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var h = HitTest(e.Location);
            if (!h.Equals(_hover)) { _hover = h; Invalidate(); }
            string? tip = null;
            if (h.Kind == HitKind.Day) tip = Settings.Decoration(NepaliDate.FromJdn(h.Value))?.Tooltip;
            else if (h.Kind == HitKind.Previous) tip = State.View == PickerView.Days ? Settings.Options.Strings.PreviousMonth : State.View == PickerView.Months ? Settings.Options.Strings.PreviousYear : Settings.Options.Strings.PreviousYears;
            else if (h.Kind == HitKind.Next) tip = State.View == PickerView.Days ? Settings.Options.Strings.NextMonth : State.View == PickerView.Months ? Settings.Options.Strings.NextYear : Settings.Options.Strings.NextYears;
            if (tip != _toolTipText)
            {
                _toolTipText = tip;
                _toolTip.SetToolTip(this, tip ?? "");
            }
            Cursor = h.Kind != HitKind.None ? Cursors.Hand : Cursors.Default;
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover.Kind != HitKind.None) { _hover = default; Invalidate(); }
        }

        // ================================================================ keyboard

        /// <inheritdoc/>
        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                case Keys.PageUp: case Keys.PageDown: case Keys.Home: case Keys.End:
                case Keys.Enter: case Keys.Space: case Keys.Escape:
                    return (keyData & Keys.Alt) == 0;
            }
            return base.IsInputKey(keyData);
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!e.Handled && HandleKey(e.KeyData)) { e.Handled = true; e.SuppressKeyPress = true; }
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        /// <inheritdoc/>
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        /// <summary>
        /// Handles a key as the calendar does when it has focus (PICKER-SPEC §5): arrows move a day/week,
        /// PageUp/PageDown a month, Shift+PageUp/PageDown a year, Home/End the start/end of the week, Enter/Space
        /// choose, Escape closes the month/year list (or the drop-down). For automation and tests. Returns true if handled.
        /// </summary>
        public bool HandleKey(Keys keyData)
        {
            if (!Enabled) return false;
            bool shift = (keyData & Keys.Shift) != 0;
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left: return State.Key(PickerKey.Left, shift);
                case Keys.Right: return State.Key(PickerKey.Right, shift);
                case Keys.Up: return State.Key(PickerKey.Up, shift);
                case Keys.Down: return State.Key(PickerKey.Down, shift);
                case Keys.PageUp: return State.Key(PickerKey.PageUp, shift);
                case Keys.PageDown: return State.Key(PickerKey.PageDown, shift);
                case Keys.Home: return State.Key(PickerKey.Home, shift);
                case Keys.End: return State.Key(PickerKey.End, shift);
                case Keys.Enter:
                case Keys.Space:
                    State.Activate();
                    return true;
                case Keys.Escape:
                    if (State.Escape()) return true;
                    if (EscapePressed != null) { EscapePressed(this, EventArgs.Empty); return true; }
                    return false;
            }
            return false;
        }

        // ================================================================ painting

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void FillRound(Graphics g, Color c, RectangleF r, float radius)
        {
            using var path = RoundRect(r, radius);
            using var b = new SolidBrush(c);
            g.FillPath(b, path);
        }

        private static void DrawRound(Graphics g, Color c, float width, RectangleF r, float radius)
        {
            using var path = RoundRect(r, radius);
            using var p = new Pen(c, width);
            g.DrawPath(p, path);
        }

        private static Color Blend(Color a, Color b, float t) =>
            Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

        private const TextFormatFlags Centered = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

        /// <inheritdoc/>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Corners outside the rounded border show the parent's background.
            if (InPopup) return;
            base.OnPaintBackground(e);
        }

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var L = MakeLayout();
            var S = Settings;
            Color bg = S.Color(ThemeColor.Background), surface = S.Color(ThemeColor.Surface), text = S.Color(ThemeColor.Text),
                muted = S.Color(ThemeColor.MutedText), primary = S.Color(ThemeColor.Primary), onPrimary = S.Color(ThemeColor.OnPrimary),
                weekend = S.Color(ThemeColor.Weekend), disabled = S.Color(ThemeColor.Disabled), range = S.Color(ThemeColor.Range),
                todayRing = S.Color(ThemeColor.TodayBorder), border = S.Color(ThemeColor.Border);
            Color hover = Blend(bg, primary, 0.10f);
            float s = L.S;
            float radius = InPopup ? 0 : S.BorderRadius * s;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var outer = new RectangleF(0.5f, 0.5f, L.Width - 1f, L.Height - 1f);
            using (var outerPath = RoundRect(outer, radius))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, outerPath);
                var oldClip = g.Clip;
                g.SetClip(outerPath, CombineMode.Intersect);
                using (var b = new SolidBrush(surface)) g.FillRectangle(b, L.Header);
                g.Clip = oldClip;
                using var p = new Pen(border, Math.Max(1f, s));
                g.DrawPath(p, outerPath);
            }

            var o = S.Options;
            var st = o.Strings;
            bool enabled = Enabled;

            // header
            DrawNavButton(g, L.Prev, true, State.CanPrevious && enabled, _hover.Kind == HitKind.Previous, primary, disabled, hover, s);
            DrawNavButton(g, L.Next, false, State.CanNext && enabled, _hover.Kind == HitKind.Next, primary, disabled, hover, s);
            if (_hover.Kind == HitKind.Title && State.View != PickerView.Years)
                FillRound(g, Blend(surface, primary, 0.08f), RectangleF.Inflate(L.Title, 0, -4 * s), 6 * s);
            TextRenderer.DrawText(g, State.Title, TitleFont, L.Title, enabled ? text : disabled, Centered);
            if (o.ShowAdDates && State.View == PickerView.Days)
                TextRenderer.DrawText(g, PickerCore.AdMonthsTitle(State.Year, State.Month, o), SmallFont, L.AdTitle, muted, Centered);

            if (State.View == PickerView.Days) PaintDays(g, L, o, text, muted, primary, onPrimary, weekend, disabled, range, todayRing, hover, enabled);
            else PaintList(g, L, text, primary, onPrimary, disabled, todayRing, hover, enabled);

            // footer
            if (!L.TodayButton.IsEmpty) DrawFooterButton(g, L.TodayButton, st.Today, _hover.Kind == HitKind.Today, primary, hover, enabled ? primary : disabled, s);
            if (!L.ClearButton.IsEmpty) DrawFooterButton(g, L.ClearButton, st.Clear, _hover.Kind == HitKind.Clear, primary, hover, enabled ? muted : disabled, s);
        }

        private void PaintDays(Graphics g, CalLayout L, PickerOptions o, Color text, Color muted, Color primary, Color onPrimary,
            Color weekend, Color disabled, Color range, Color todayRing, Color hover, bool enabled)
        {
            float s = L.S;
            var view = State.BuildMonth();
            for (int c = 0; c < 7; c++)
            {
                var wd = view.Weekdays[c];
                var r = new Rectangle(L.WeekRow.Left + c * L.Cell, L.WeekRow.Top, L.Cell, L.WeekH);
                TextRenderer.DrawText(g, wd.Short, WeekFont, r, wd.Weekend ? weekend : muted, Centered);
            }
            float inset = 3 * s;
            float rad = Math.Min(Settings.BorderRadius * s, (L.Cell - 2 * inset) / 2f);
            bool showFocus = (Focused || InPopup) && enabled;
            for (int i = 0; i < 42; i++)
            {
                var cell = view.Cells[i];
                if (cell.Date == null || cell.Hidden) continue;
                var date = cell.Date.Value;
                var r = CellRect(L, i);
                var inner = RectangleF.Inflate(r, -inset, -inset);
                var deco = Settings.Decoration(date);

                // range band: continuous across the row
                if (cell.InRange && !(cell.RangeStart && cell.RangeEnd))
                {
                    float left = r.Left, right = r.Right;
                    if (cell.RangeStart) left = r.Left + r.Width / 2f;
                    if (cell.RangeEnd) right = r.Left + r.Width / 2f;
                    using var b = new SolidBrush(range);
                    g.FillRectangle(b, left, inner.Top, right - left, inner.Height);
                }
                if (deco != null && !deco.BackColor.IsEmpty && !cell.Selected) FillRound(g, deco.BackColor, inner, rad);
                bool hovered = _hover.Kind == HitKind.Day && _hover.Value == date.ToJdn() && !cell.Disabled;
                if (cell.Selected) FillRound(g, primary, inner, rad);
                else if (hovered) FillRound(g, hover, inner, rad);
                if (cell.Today)
                {
                    if (cell.Selected) DrawRound(g, onPrimary, Math.Max(1f, 1.5f * s), RectangleF.Inflate(inner, -2.5f * s, -2.5f * s), Math.Max(0, rad - 2.5f * s));
                    else DrawRound(g, todayRing, Math.Max(1.2f, 1.6f * s), inner, rad);
                }
                if (showFocus && cell.Focused && Focused)
                    DrawRound(g, cell.Selected ? onPrimary : primary, Math.Max(1f, 2f * s), RectangleF.Inflate(inner, 1.5f * s, 1.5f * s), rad + 1.5f * s);

                Color fg;
                if (!enabled || cell.Disabled) fg = disabled;
                else if (cell.Selected) fg = onPrimary;
                else if (deco != null && !deco.TextColor.IsEmpty) fg = deco.TextColor;
                else if (!cell.InMonth) fg = Blend(cell.Weekend ? weekend : muted, Settings.Color(ThemeColor.Background), 0.25f);
                else if (cell.Weekend) fg = weekend;
                else fg = text;

                var numRect = Rectangle.Round(inner);
                if (o.ShowAdDates) numRect.Height = (int)(inner.Height * 0.78f);
                TextRenderer.DrawText(g, cell.Label, cell.Selected || cell.Today ? BoldFont : Font, numRect, fg, Centered);
                if (o.ShowAdDates && cell.AdLabel.Length > 0)
                {
                    var ad = new Rectangle((int)inner.Left, (int)(inner.Bottom - inner.Height * 0.42f), (int)(inner.Width - 2 * s), (int)(inner.Height * 0.42f));
                    TextRenderer.DrawText(g, cell.AdLabel, SmallFont, ad, cell.Selected ? onPrimary : cell.Disabled ? disabled : muted,
                        TextFormatFlags.Right | TextFormatFlags.Bottom | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                }
                if (deco != null)
                {
                    if (!deco.DotColor.IsEmpty)
                    {
                        float d = Math.Max(3f, 4.5f * s);
                        float y = o.ShowAdDates ? inner.Bottom - d - 2 * s : inner.Bottom - d - 2.5f * s;
                        float x = o.ShowAdDates ? inner.Left + 4 * s : inner.Left + (inner.Width - d) / 2f;
                        using var b = new SolidBrush(cell.Selected ? onPrimary : deco.DotColor);
                        g.FillEllipse(b, x, y, d, d);
                    }
                    if (!string.IsNullOrEmpty(deco.Label))
                    {
                        var lr = new Rectangle((int)inner.Left, (int)inner.Top, (int)(inner.Width - 1 * s), (int)(inner.Height * 0.45f));
                        TextRenderer.DrawText(g, deco.Label, SmallFont, lr, cell.Selected ? onPrimary : (deco.DotColor.IsEmpty ? weekend : deco.DotColor),
                            TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
                    }
                }
            }
        }

        private void PaintList(Graphics g, CalLayout L, Color text, Color primary, Color onPrimary, Color disabled, Color ring, Color hover, bool enabled)
        {
            float s = L.S;
            var grid = State.BuildGrid();
            float rad = Math.Min(Settings.BorderRadius * s, 12 * s);
            for (int i = 0; i < grid.Items.Count; i++)
            {
                var it = grid.Items[i];
                var r = ListItemRect(L, i, grid.Columns, grid.Items.Count);
                bool hovered = _hover.Kind == HitKind.ListItem && _hover.Value == it.Value && !it.Disabled;
                if (it.Selected) FillRound(g, primary, r, rad);
                else if (hovered) FillRound(g, hover, r, rad);
                if (it.Current && !it.Selected) DrawRound(g, ring, Math.Max(1f, 1.4f * s), r, rad);
                if (Focused && State.GridFocus == it.Value)
                    DrawRound(g, it.Selected ? onPrimary : primary, Math.Max(1f, 2f * s), RectangleF.Inflate(r, -2 * s, -2 * s), rad);
                Color fg = !enabled || it.Disabled ? disabled : it.Selected ? onPrimary : text;
                TextRenderer.DrawText(g, it.Label, it.Selected ? BoldFont : Font, r, fg, Centered);
            }
        }

        private static void DrawNavButton(Graphics g, Rectangle r, bool left, bool enabled, bool hovered, Color color, Color disabled, Color hover, float s)
        {
            if (hovered && enabled) { using var b = new SolidBrush(hover); g.FillEllipse(b, r); }
            float cx = r.Left + r.Width / 2f, cy = r.Top + r.Height / 2f, a = 4.5f * s;
            using var p = new Pen(enabled ? color : disabled, Math.Max(1.5f, 2f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            if (left) g.DrawLines(p, new[] { new PointF(cx + a / 2, cy - a), new PointF(cx - a / 2, cy), new PointF(cx + a / 2, cy + a) });
            else g.DrawLines(p, new[] { new PointF(cx - a / 2, cy - a), new PointF(cx + a / 2, cy), new PointF(cx - a / 2, cy + a) });
        }

        private void DrawFooterButton(Graphics g, Rectangle r, string label, bool hovered, Color primary, Color hover, Color fg, float s)
        {
            if (hovered && Enabled) FillRound(g, hover, r, 8 * s);
            TextRenderer.DrawText(g, label, BoldFont, r, fg, Centered);
        }

        // ================================================================ accessibility

        /// <inheritdoc/>
        protected override AccessibleObject CreateAccessibilityInstance() => new CalendarAccessibleObject(this);

        internal sealed class AccPart
        {
            public string Name = "";
            public AccessibleRole Role;
            public AccessibleStates States;
            public Rectangle Bounds;
            public string? DefaultAction;
            public Hit Hit;
        }

        internal List<AccPart> AccessibleParts()
        {
            var L = MakeLayout();
            var st = Settings.Options.Strings;
            var list = new List<AccPart>();
            bool days = State.View == PickerView.Days;
            list.Add(new AccPart
            {
                Name = days ? st.PreviousMonth : State.View == PickerView.Months ? st.PreviousYear : st.PreviousYears,
                Role = AccessibleRole.PushButton, Bounds = L.Prev, DefaultAction = "Press",
                States = State.CanPrevious ? AccessibleStates.Focusable : AccessibleStates.Unavailable,
                Hit = new Hit { Kind = HitKind.Previous },
            });
            list.Add(new AccPart
            {
                Name = State.Title + ". " + (days ? st.ChooseMonth : st.ChooseYear),
                Role = AccessibleRole.PushButton, Bounds = L.Title, DefaultAction = "Press",
                Hit = new Hit { Kind = HitKind.Title },
            });
            list.Add(new AccPart
            {
                Name = days ? st.NextMonth : State.View == PickerView.Months ? st.NextYear : st.NextYears,
                Role = AccessibleRole.PushButton, Bounds = L.Next, DefaultAction = "Press",
                States = State.CanNext ? AccessibleStates.Focusable : AccessibleStates.Unavailable,
                Hit = new Hit { Kind = HitKind.Next },
            });
            if (days)
            {
                var view = State.BuildMonth();
                for (int i = 0; i < 42; i++)
                {
                    var c = view.Cells[i];
                    if (c.Date == null || c.Hidden) continue;
                    var states = AccessibleStates.Selectable | AccessibleStates.Focusable;
                    if (c.Selected || (c.InRange && Settings.Options.RangeMode)) states |= AccessibleStates.Selected;
                    if (c.Focused) states |= AccessibleStates.Focused;
                    if (c.Disabled) states = AccessibleStates.Unavailable;
                    list.Add(new AccPart
                    {
                        Name = c.AccessibleName, Role = AccessibleRole.Cell, Bounds = CellRect(L, i), States = states,
                        DefaultAction = "Select", Hit = new Hit { Kind = HitKind.Day, Value = c.Date.Value.ToJdn() },
                    });
                }
            }
            else
            {
                var grid = State.BuildGrid();
                for (int i = 0; i < grid.Items.Count; i++)
                {
                    var it = grid.Items[i];
                    var states = it.Disabled ? AccessibleStates.Unavailable : AccessibleStates.Focusable | AccessibleStates.Selectable;
                    if (it.Selected) states |= AccessibleStates.Selected;
                    if (State.GridFocus == it.Value) states |= AccessibleStates.Focused;
                    list.Add(new AccPart
                    {
                        Name = State.View == PickerView.Months ? it.Label + " " + grid.Title : it.Label,
                        Role = AccessibleRole.ListItem, Bounds = ListItemRect(L, i, grid.Columns, grid.Items.Count), States = states,
                        DefaultAction = "Select", Hit = new Hit { Kind = HitKind.ListItem, Value = it.Value },
                    });
                }
            }
            if (!L.TodayButton.IsEmpty) list.Add(new AccPart { Name = st.Today, Role = AccessibleRole.PushButton, Bounds = L.TodayButton, DefaultAction = "Press", Hit = new Hit { Kind = HitKind.Today } });
            if (!L.ClearButton.IsEmpty) list.Add(new AccPart { Name = st.Clear, Role = AccessibleRole.PushButton, Bounds = L.ClearButton, DefaultAction = "Press", Hit = new Hit { Kind = HitKind.Clear } });
            return list;
        }

        private int AccessibleIndexOfFocus()
        {
            var parts = AccessibleParts();
            for (int i = 0; i < parts.Count; i++) if ((parts[i].States & AccessibleStates.Focused) != 0) return i;
            return -1;
        }

        internal void ActivatePart(AccPart part) => Activate(part.Hit);

        private sealed class CalendarAccessibleObject : ControlAccessibleObject
        {
            private readonly NepaliMonthCalendar _cal;

            public CalendarAccessibleObject(NepaliMonthCalendar owner) : base(owner) { _cal = owner; }

            public override string? Name
            {
                get => base.Name ?? (_cal.Settings.Options.Strings.Calendar + ", " + _cal.State.Title);
                set => base.Name = value;
            }

            public override AccessibleRole Role => AccessibleRole.Table;

            public override int GetChildCount() => _cal.AccessibleParts().Count;

            public override AccessibleObject? GetChild(int index)
            {
                var parts = _cal.AccessibleParts();
                return index >= 0 && index < parts.Count ? new PartAccessibleObject(_cal, this, parts[index], index) : null;
            }

            public override AccessibleObject? GetFocused()
            {
                if (!_cal.Focused) return base.GetFocused();
                int i = _cal.AccessibleIndexOfFocus();
                return i >= 0 ? GetChild(i) : this;
            }

            public override AccessibleObject? HitTest(int x, int y)
            {
                var p = _cal.PointToClient(new Point(x, y));
                var parts = _cal.AccessibleParts();
                for (int i = 0; i < parts.Count; i++) if (parts[i].Bounds.Contains(p)) return GetChild(i);
                return base.HitTest(x, y);
            }
        }

        private sealed class PartAccessibleObject : AccessibleObject
        {
            private readonly NepaliMonthCalendar _cal;
            private readonly AccessibleObject _parent;
            private readonly AccPart _part;
            private readonly int _index;

            public PartAccessibleObject(NepaliMonthCalendar cal, AccessibleObject parent, AccPart part, int index)
            { _cal = cal; _parent = parent; _part = part; _index = index; }

            public override string? Name { get => _part.Name; set { } }
            public override AccessibleRole Role => _part.Role;
            public override AccessibleStates State => _part.States;
            public override AccessibleObject Parent => _parent;
            public override Rectangle Bounds => _cal.IsHandleCreated ? _cal.RectangleToScreen(_part.Bounds) : _part.Bounds;
            public override string? DefaultAction => (_part.States & AccessibleStates.Unavailable) != 0 ? null : _part.DefaultAction;
            public override void DoDefaultAction()
            {
                if ((_part.States & AccessibleStates.Unavailable) == 0) _cal.ActivatePart(_part);
            }

            public override AccessibleObject? Navigate(AccessibleNavigation navdir)
            {
                switch (navdir)
                {
                    case AccessibleNavigation.Next: case AccessibleNavigation.Right: case AccessibleNavigation.Down:
                        return _parent.GetChild(_index + 1);
                    case AccessibleNavigation.Previous: case AccessibleNavigation.Left: case AccessibleNavigation.Up:
                        return _index > 0 ? _parent.GetChild(_index - 1) : null;
                }
                return base.Navigate(navdir);
            }

            public override void Select(AccessibleSelection flags)
            {
                if ((flags & (AccessibleSelection.AddSelection | AccessibleSelection.TakeSelection)) != 0) DoDefaultAction();
                if ((flags & AccessibleSelection.TakeFocus) != 0 && _cal.CanFocus) _cal.Focus();
            }
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                State.Changed -= OnStateChanged;
                State.Committed -= OnStateCommitted;
                _toolTip.Dispose();
                DisposeFonts();
            }
            base.Dispose(disposing);
        }
    }
}
