// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.WinForms
{
    /// <summary>
    /// A drop-down Bikram Sambat date field, like <see cref="DateTimePicker"/>: a text box that accepts typed dates
    /// (<c>yyyy-MM-dd</c>, <c>yyyy/MM/dd</c>, <c>d MMMM yyyy</c>, Devanagari digits) and a button that opens a
    /// <see cref="NepaliMonthCalendar"/>. Alt+Down or F4 opens the calendar, Escape closes it. Every date follows
    /// Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the Surya Siddhanta.
    /// </summary>
    [ToolboxItem(true)]
    [Description("Bikram Sambat (Nepali) drop-down date picker by ionepal.")]
    public class NepaliDatePicker : NepaliDateControlBase
    {
        private readonly TextBox _text;
        private readonly NepaliMonthCalendar _calendar;
        private readonly ToolStripDropDown _dropDown;
        private readonly ToolStripControlHost _host;
        private readonly ToolTip _toolTip = new ToolTip();
        private bool _readOnly;
        private string? _inputError;
        private bool _hoverButton;
        private bool _settingText;
        private DateTime _closedAt;

        /// <summary>Creates a date field.</summary>
        public NepaliDatePicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleRole = AccessibleRole.ComboBox;

            // Like DateTimePicker, the field draws its text itself; the text box appears only while it has focus.
            _text = new TextBox { BorderStyle = BorderStyle.None, TabStop = false, Visible = false };
            _text.KeyDown += OnTextKeyDown;
            _text.Leave += (s, e) =>
            {
                if (!DroppedDown) CommitText();
                if (!DroppedDown) _text.Visible = false;
                Invalidate();
            };
            _text.Enter += (s, e) => Invalidate();
            _text.TextChanged += (s, e) => { if (!_settingText) base.OnTextChanged(EventArgs.Empty); Invalidate(); };
            Controls.Add(_text);

            _calendar = new NepaliMonthCalendar(Settings, State) { TabStop = true };
            _calendar.Committed += (s, e) => CloseDropDown();
            _calendar.EscapePressed += (s, e) => CloseDropDown();
            _host = new ToolStripControlHost(_calendar) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false };
            _dropDown = new ToolStripDropDown { Padding = Padding.Empty, AutoClose = true, DropShadowEnabled = true };
            _dropDown.Items.Add(_host);
            _dropDown.Closed += OnDropDownClosed;

            State.ValueChanged += (a, b) => UpdateText();
            State.RangeChanged += UpdateText;
            Size = new Size((int)(200 * ScaleFactor), PreferredHeight);
            ApplyColors();
            UpdateText();
        }

        // ================================================================ properties

        /// <summary>The calendar shown in the drop-down (shares this field's settings and value).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public NepaliMonthCalendar DropDownCalendar => _calendar;

        /// <summary>The text box of the field.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TextBox TextBox => _text;

        /// <summary>True while the calendar drop-down is open.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool DroppedDown => _dropDown.Visible;

        /// <summary>The value can be seen and copied but not changed.</summary>
        [Category("Nepali Date"), Description("The value can be seen and copied but not changed."), DefaultValue(false)]
        public bool ReadOnly
        {
            get => _readOnly;
            set { _readOnly = value; _text.ReadOnly = value; Invalidate(); }
        }

        /// <summary>The message shown when the typed text is not a date that can be chosen; null when the text is fine.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string? InputError
        {
            get => _inputError;
            private set
            {
                if (_inputError == value) return;
                _inputError = value;
                _toolTip.SetToolTip(_text, value ?? "");
                Invalidate();
                InputErrorChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>The text shown in the field.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
#pragma warning disable CS8765 // Control.Text accepts null on .NET 8
        public override string Text
        {
            get => _text.Text;
            set => _text.Text = value ?? "";
        }
#pragma warning restore CS8765

        /// <summary>The calendar drop-down opened.</summary>
        [Category("Nepali Date"), Description("Raised when the calendar drop-down opens.")]
        public event EventHandler? DropDown;

        /// <summary>The calendar drop-down closed.</summary>
        [Category("Nepali Date"), Description("Raised when the calendar drop-down closes.")]
        public event EventHandler? CloseUp;

        /// <summary><see cref="InputError"/> changed.</summary>
        [Category("Nepali Date"), Description("Raised when the typed text becomes invalid or valid again.")]
        public event EventHandler? InputErrorChanged;

        // ================================================================ layout and colours

        private int Pad => (int)Math.Round(6 * ScaleFactor);

        private int PreferredHeight => Math.Max(_text.PreferredHeight + 2 * Pad + 2, (int)Math.Round(30 * ScaleFactor));

        private int ButtonWidth => Height;

        /// <inheritdoc/>
        public override Size GetPreferredSize(Size proposedSize) => new Size((int)(200 * ScaleFactor), PreferredHeight);

        /// <inheritdoc/>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            base.SetBoundsCore(x, y, width, PreferredHeight, specified);
        }

        /// <inheritdoc/>
        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int pad = Pad, h = _text.PreferredHeight;
            _text.SetBounds(pad + 2, (Height - h) / 2 + 1, Math.Max(10, Width - ButtonWidth - pad - 2), h);
        }

        /// <inheritdoc/>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            _calendar.Font = Font;
            Height = PreferredHeight;
            PerformLayout();
        }

        /// <inheritdoc/>
        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Height = PreferredHeight;
            PerformLayout();
        }

        internal override void OnSettingsChanged(bool layout)
        {
            ApplyColors();
            UpdateText();
            _dropDown.DropShadowEnabled = Settings.ShowShadow;
            Invalidate();
        }

        private void ApplyColors()
        {
            _text.BackColor = Settings.Color(ThemeColor.Background);
            _text.ForeColor = Settings.Color(ThemeColor.Text);
            _text.AccessibleName = Settings.Options.RangeMode ? Settings.Options.Strings.ChooseRange : Settings.Options.Strings.ChooseDate;
            ApplyPlaceholder();
        }

        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private void ApplyPlaceholder()
        {
            if (_text.IsHandleCreated) SendMessage(_text.Handle, EM_SETCUEBANNER, (IntPtr)1, Settings.Options.EffectivePlaceholder);
        }

        /// <inheritdoc/>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_text.IsHandleCreated) ApplyPlaceholder();
            else _text.HandleCreated += (s, a) => ApplyPlaceholder();
        }

        // ================================================================ text

        private void UpdateText()
        {
            var o = Settings.Options;
            string t = o.RangeMode ? PickerCore.FormatRange(State.RangeStart, State.RangeEnd, o) : PickerCore.FormatDate(State.Value, null, o);
            _settingText = true;
            try { _text.Text = t; }
            finally { _settingText = false; }
            base.OnTextChanged(EventArgs.Empty);
            InputError = null;
        }

        /// <summary>
        /// Commits the typed text as the value (or range): empty clears it; a date that does not parse or cannot be
        /// chosen sets <see cref="InputError"/> and keeps the old value. Called on Enter and when the field loses focus.
        /// </summary>
        public bool CommitText()
        {
            if (_readOnly) return false;
            var o = Settings.Options;
            string current = o.RangeMode ? PickerCore.FormatRange(State.RangeStart, State.RangeEnd, o) : PickerCore.FormatDate(State.Value, null, o);
            if (_text.Text == current) { InputError = null; return true; }
            var r = PickerCore.CommitText(_text.Text, o);
            if (!r.Ok) { InputError = PickerCore.ErrorText(r.Error, o); return false; }
            if (o.RangeMode) State.SetRange(r.Start, r.End);
            else State.SetValue(r.Value);
            UpdateText();
            return true;
        }

        private void OnTextKeyDown(object? sender, KeyEventArgs e)
        {
            if ((e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.F4)
            {
                if (DroppedDown) CloseDropDown(); else ShowDropDown();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                CommitText();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape && _inputError != null)
            {
                UpdateText();
                e.Handled = e.SuppressKeyPress = true;
            }
        }


        /// <summary>Shows the text box for typing and gives it focus.</summary>
        private void BeginEdit()
        {
            if (!Enabled) return;
            if (!_text.Visible) { _text.Visible = true; PerformLayout(); }
            if (_text.CanFocus && !_text.Focused) { _text.Focus(); _text.SelectAll(); }
            Invalidate();
        }

        /// <inheritdoc/>
        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            BeginEdit();
        }

        /// <inheritdoc/>
        protected override AccessibleObject CreateAccessibilityInstance() => new PickerAccessibleObject(this);

        private sealed class PickerAccessibleObject : ControlAccessibleObject
        {
            private readonly NepaliDatePicker _p;
            public PickerAccessibleObject(NepaliDatePicker owner) : base(owner) { _p = owner; }
            public override string? Name
            {
                get => base.Name ?? (_p.Settings.Options.RangeMode ? _p.Settings.Options.Strings.ChooseRange : _p.Settings.Options.Strings.ChooseDate);
                set => base.Name = value;
            }
            public override string? Value { get => _p._text.Text; set { if (!_p._readOnly) _p._text.Text = value ?? ""; } }
            public override AccessibleRole Role => AccessibleRole.ComboBox;
            public override string? DefaultAction => _p.Settings.Options.Strings.OpenCalendar;
            public override void DoDefaultAction() { if (_p.DroppedDown) _p.CloseDropDown(); else _p.ShowDropDown(); }
        }
        /// <summary>
        /// Handles a key as the field does when it has focus (Alt+Down / F4 open the calendar, Enter commits the text,
        /// Escape undoes invalid text). For automation and tests. Returns true if handled.
        /// </summary>
        public bool HandleKey(Keys keyData)
        {
            var e = new KeyEventArgs(keyData);
            OnTextKeyDown(_text, e);
            return e.Handled;
        }

        // ================================================================ drop-down

        /// <summary>Opens the calendar under the field (does nothing when disabled or read-only).</summary>
        public void ShowDropDown()
        {
            if (!Enabled || _readOnly || DroppedDown || !IsHandleCreated) return;
            if (!CommitText()) { /* keep the error; still open on the current value */ }
            State.ResetView();
            _calendar.Font = Font;
            _calendar.Size = _calendar.GetPreferredSize(Size.Empty);
            _host.Size = _calendar.Size;
            _dropDown.DropShadowEnabled = Settings.ShowShadow;
            _dropDown.Show(this, new Point(0, Height));
            _calendar.Focus();
            Invalidate();
            OnDropDown(EventArgs.Empty);
        }

        /// <summary>Closes the calendar.</summary>
        public void CloseDropDown()
        {
            if (DroppedDown) _dropDown.Close(ToolStripDropDownCloseReason.CloseCalled);
        }

        private void OnDropDownClosed(object? sender, ToolStripDropDownClosedEventArgs e)
        {
            _closedAt = DateTime.UtcNow;
            UpdateText();
            if (e.CloseReason != ToolStripDropDownCloseReason.AppClicked) BeginEdit();
            else if (!_text.Focused) _text.Visible = false;
            Invalidate();
            OnCloseUp(EventArgs.Empty);
        }

        /// <summary>Raises <see cref="DropDown"/>.</summary>
        protected virtual void OnDropDown(EventArgs e) => DropDown?.Invoke(this, e);

        /// <summary>Raises <see cref="CloseUp"/>.</summary>
        protected virtual void OnCloseUp(EventArgs e) => CloseUp?.Invoke(this, e);

        private Rectangle ButtonRect => new Rectangle(Width - ButtonWidth, 0, ButtonWidth, Height);

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (ButtonRect.Contains(e.Location))
            {
                // A click on the button that just closed the drop-down (AutoClose) must not reopen it.
                if (!DroppedDown && (DateTime.UtcNow - _closedAt).TotalMilliseconds > 250) ShowDropDown();
                else CloseDropDown();
            }
            else BeginEdit();
        }

        /// <inheritdoc/>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool h = ButtonRect.Contains(e.Location);
            if (h != _hoverButton) { _hoverButton = h; Invalidate(); }
            Cursor = h ? Cursors.Hand : Cursors.IBeam;
            _toolTip.SetToolTip(this, h ? Settings.Options.Strings.OpenCalendar : "");
        }

        /// <inheritdoc/>
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverButton) { _hoverButton = false; Invalidate(); }
        }

        /// <inheritdoc/>
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) CloseDropDown();
            Invalidate();
        }

        // ================================================================ painting

        /// <inheritdoc/>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            float s = ScaleFactor;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = Settings.Color(ThemeColor.Background), border = Settings.Color(ThemeColor.Border),
                primary = Settings.Color(ThemeColor.Primary), muted = Settings.Color(ThemeColor.MutedText),
                disabled = Settings.Color(ThemeColor.Disabled), weekend = Settings.Color(ThemeColor.Weekend);
            bool focused = _text.Focused || DroppedDown;
            Color line = !Enabled ? disabled : _inputError != null ? weekend : focused ? primary : border;
            float radius = Math.Min(Settings.BorderRadius * s * 0.6f, Height / 2f);
            var r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (var path = Round(r, radius))
            {
                using (var b = new SolidBrush(bg)) g.FillPath(b, path);
                using var p = new Pen(line, focused || _inputError != null ? Math.Max(1.5f, 1.5f * s) : Math.Max(1f, s));
                g.DrawPath(p, path);
            }
            if (!_text.Visible)
            {
                // The text box is hidden while the field is not being edited: draw the value (or placeholder) at its place.
                bool empty = _text.Text.Length == 0;
                string shown = empty ? Settings.Options.EffectivePlaceholder : _text.Text;
                Color fg = !Enabled ? disabled : empty ? muted : Settings.Color(ThemeColor.Text);
                var tr = _text.Bounds;
                tr.Inflate(0, 4);
                TextRenderer.DrawText(g, shown, Font, tr, fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);
            }
            // calendar icon
            var br = ButtonRect;
            if (_hoverButton && Enabled && !_readOnly)
            {
                using var hb = new SolidBrush(Color.FromArgb(28, primary));
                using var hp = Round(RectangleF.Inflate(br, -4 * s, -4 * s), 6 * s);
                g.FillPath(hb, hp);
            }
            Color ic = !Enabled || _readOnly ? disabled : (_hoverButton || DroppedDown ? primary : muted);
            float w = 14 * s, h = 13 * s, x = br.Left + (br.Width - w) / 2f, y = br.Top + (br.Height - h) / 2f + 0.5f * s;
            using (var p = new Pen(ic, Math.Max(1.2f, 1.5f * s)) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                using (var body = Round(new RectangleF(x, y + 1.5f * s, w, h - 1.5f * s), 2.5f * s)) g.DrawPath(p, body);
                g.DrawLine(p, x, y + 5.5f * s, x + w, y + 5.5f * s);
                g.DrawLine(p, x + 4 * s, y, x + 4 * s, y + 3 * s);
                g.DrawLine(p, x + w - 4 * s, y, x + w - 4 * s, y + 3 * s);
            }
            using (var b = new SolidBrush(ic)) g.FillRectangle(b, x + 3 * s, y + 8 * s, 2.5f * s, 2.5f * s);
        }

        private static GraphicsPath Round(RectangleF r, float radius)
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

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dropDown.Closed -= OnDropDownClosed;
                _dropDown.Dispose();
                _calendar.Dispose();
                _toolTip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
