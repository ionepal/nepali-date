// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The result rules of the popup calendar, and the text rules of the date field. Plain C# (tested without MAUI).
using System;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>
    /// One opening of the popup calendar. Single mode: choosing a day, Today or Clear finishes at once. Range mode:
    /// picks only change the range; OK finishes (allowed when both ends are set, or nothing is). Cancel, the back
    /// button and a tap outside finish as cancelled. Finishes once.
    /// </summary>
    internal sealed class DialogSession
    {
        private readonly CalendarState _state;

        public DialogSession(CalendarState state, bool rangeMode)
        {
            _state = state;
            RangeMode = rangeMode;
            _state.Committed += OnCommitted;
        }

        public bool RangeMode { get; }
        public NepaliDatePickerResult? Result { get; private set; }
        public bool IsCompleted => Result != null;
        public event Action<NepaliDatePickerResult>? Completed;

        /// <summary>A range can be confirmed when it is complete or empty.</summary>
        public static bool CanConfirm(NepaliDate? start, NepaliDate? end) => (start == null) == (end == null);

        public bool CanOk => !RangeMode || CanConfirm(_state.RangeStart, _state.RangeEnd);

        private void OnCommitted()
        {
            if (!RangeMode) Finish(NepaliDatePickerResult.ForValue(_state.Value));
        }

        public bool Ok()
        {
            if (IsCompleted || !CanOk) return false;
            Finish(RangeMode ? NepaliDatePickerResult.ForRange(_state.RangeStart, _state.RangeEnd) : NepaliDatePickerResult.ForValue(_state.Value));
            return true;
        }

        public void Cancel() => Finish(NepaliDatePickerResult.Cancelled);

        private void Finish(NepaliDatePickerResult result)
        {
            if (Result != null) return;
            Result = result;
            _state.Committed -= OnCommitted;
            Completed?.Invoke(result);
        }
    }

    internal readonly struct FieldCommit
    {
        public FieldCommit(bool unchanged, CommitResult result, string errorText)
        { Unchanged = unchanged; Result = result; ErrorText = errorText; }
        /// <summary>The text is what the field already shows: nothing to do.</summary>
        public bool Unchanged { get; }
        public CommitResult Result { get; }
        public bool Ok => Unchanged || Result.Ok;
        public string ErrorText { get; }
    }

    /// <summary>What the date field shows and how typed text is taken.</summary>
    internal static class FieldLogic
    {
        public static string DisplayText(PickerOptions o, NepaliDate? value, NepaliDate? start, NepaliDate? end) =>
            o.RangeMode ? PickerCore.FormatRange(start, end, o) : PickerCore.FormatDate(value, null, o);

        public static string Placeholder(PickerOptions o) => o.EffectivePlaceholder;

        /// <summary>Accessible name of the field, e.g. "Choose date, 15 Baisakh 2082".</summary>
        public static string AccessibleName(PickerOptions o, string displayText)
        {
            string label = o.RangeMode ? o.Strings.ChooseRange : o.Strings.ChooseDate;
            return displayText.Length > 0 ? label + ", " + displayText : label;
        }

        /// <summary>Typed text: unchanged (same as shown), cleared (empty), a valid date/range, or an error in the picker's language.</summary>
        public static FieldCommit Commit(string? text, PickerOptions o, string currentDisplay)
        {
            string t = (text ?? "").Trim();
            if (t.Length > 0 && t == currentDisplay.Trim()) return new FieldCommit(true, default, "");
            var r = PickerCore.CommitText(t, o);
            return new FieldCommit(false, r, r.Ok ? "" : PickerCore.ErrorText(r.Error, o));
        }
    }
}
