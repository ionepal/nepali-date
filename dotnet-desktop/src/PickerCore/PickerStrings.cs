// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Shared, UI-free picker logic. These files are compiled (as linked source) into IoNepal.NepaliDate.WinForms,
// IoNepal.NepaliDate.Wpf and the test app; everything here is internal.
using System;
using System.Collections.Generic;

namespace IoNepal.NepaliDate.Pickers
{
    /// <summary>The words the pickers show and announce, in one language (en, ne or hi).</summary>
    internal sealed class PickerStrings
    {
        public string Today = "", Clear = "", Cancel = "", Ok = "";
        public string Placeholder = "", PlaceholderRange = "";
        public string PreviousMonth = "", NextMonth = "", PreviousYear = "", NextYear = "", PreviousYears = "", NextYears = "";
        public string ChooseMonth = "", ChooseYear = "", Calendar = "", OpenCalendar = "", ChooseDate = "", ChooseRange = "";
        public string Selected = "", RangeStart = "", RangeEnd = "", Unavailable = "";
        public string InvalidDate = "", OutOfRange = "", To = "";
        public string[] AdMonths = new string[12];

        public static readonly PickerStrings En = new PickerStrings
        {
            Today = "Today", Clear = "Clear", Cancel = "Cancel", Ok = "OK",
            Placeholder = "Select date", PlaceholderRange = "Select date range",
            PreviousMonth = "Previous month", NextMonth = "Next month",
            PreviousYear = "Previous year", NextYear = "Next year",
            PreviousYears = "Previous years", NextYears = "Next years",
            ChooseMonth = "Choose month", ChooseYear = "Choose year",
            Calendar = "Calendar", OpenCalendar = "Open calendar", ChooseDate = "Choose date", ChooseRange = "Choose date range",
            Selected = "selected", RangeStart = "start of range", RangeEnd = "end of range", Unavailable = "unavailable",
            InvalidDate = "Enter a valid date, for example 2082-01-15", OutOfRange = "This date cannot be chosen", To = "to",
            AdMonths = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" },
        };

        public static readonly PickerStrings Ne = new PickerStrings
        {
            Today = "आज", Clear = "हटाउनुहोस्", Cancel = "रद्द गर्नुहोस्", Ok = "ठीक छ",
            Placeholder = "मिति छान्नुहोस्", PlaceholderRange = "मिति अवधि छान्नुहोस्",
            PreviousMonth = "अघिल्लो महिना", NextMonth = "अर्को महिना",
            PreviousYear = "अघिल्लो वर्ष", NextYear = "अर्को वर्ष",
            PreviousYears = "अघिल्ला वर्षहरू", NextYears = "अर्का वर्षहरू",
            ChooseMonth = "महिना छान्नुहोस्", ChooseYear = "वर्ष छान्नुहोस्",
            Calendar = "पात्रो", OpenCalendar = "पात्रो खोल्नुहोस्", ChooseDate = "मिति छान्नुहोस्", ChooseRange = "मिति अवधि छान्नुहोस्",
            Selected = "छानिएको", RangeStart = "अवधिको सुरु", RangeEnd = "अवधिको अन्त्य", Unavailable = "उपलब्ध छैन",
            InvalidDate = "सही मिति लेख्नुहोस्, जस्तै २०८२-०१-१५", OutOfRange = "यो मिति छान्न मिल्दैन", To = "देखि",
            AdMonths = new[] { "जनवरी", "फेब्रुअरी", "मार्च", "अप्रिल", "मे", "जुन", "जुलाई", "अगस्ट", "सेप्टेम्बर", "अक्टोबर", "नोभेम्बर", "डिसेम्बर" },
        };

        public static readonly PickerStrings Hi = new PickerStrings
        {
            Today = "आज", Clear = "साफ़ करें", Cancel = "रद्द करें", Ok = "ठीक है",
            Placeholder = "तारीख चुनें", PlaceholderRange = "तारीख सीमा चुनें",
            PreviousMonth = "पिछला महीना", NextMonth = "अगला महीना",
            PreviousYear = "पिछला वर्ष", NextYear = "अगला वर्ष",
            PreviousYears = "पिछले वर्ष", NextYears = "अगले वर्ष",
            ChooseMonth = "महीना चुनें", ChooseYear = "वर्ष चुनें",
            Calendar = "कैलेंडर", OpenCalendar = "कैलेंडर खोलें", ChooseDate = "तारीख चुनें", ChooseRange = "तारीख सीमा चुनें",
            Selected = "चयनित", RangeStart = "सीमा की शुरुआत", RangeEnd = "सीमा का अंत", Unavailable = "उपलब्ध नहीं",
            InvalidDate = "सही तारीख लिखें, जैसे २०८२-०१-१५", OutOfRange = "यह तारीख नहीं चुनी जा सकती", To = "से",
            AdMonths = new[] { "जनवरी", "फ़रवरी", "मार्च", "अप्रैल", "मई", "जून", "जुलाई", "अगस्त", "सितंबर", "अक्टूबर", "नवंबर", "दिसंबर" },
        };

        /// <summary>The set for en, ne or hi; any other code gives ne (the default language).</summary>
        public static PickerStrings Of(string? language) =>
            language == "en" ? En : language == "hi" ? Hi : Ne;
    }

    /// <summary>A key the calendar reacts to (PICKER-SPEC §5).</summary>
    internal enum PickerKey { None, Left, Right, Up, Down, PageUp, PageDown, Home, End }

    /// <summary>What the calendar shows: days of a month, the 12 months of a year, or a page of years.</summary>
    internal enum PickerView { Days, Months, Years }

    /// <summary>Outcome of committing typed text.</summary>
    internal enum CommitError { None, Invalid, Disabled }

    internal readonly struct CommitResult
    {
        public CommitResult(bool ok, NepaliDate? value, NepaliDate? start, NepaliDate? end, CommitError error)
        { Ok = ok; Value = value; Start = start; End = end; Error = error; }
        public bool Ok { get; }
        public NepaliDate? Value { get; }
        public NepaliDate? Start { get; }
        public NepaliDate? End { get; }
        public CommitError Error { get; }
    }

    /// <summary>One day cell of a 6 × 7 month view.</summary>
    internal sealed class DayCell
    {
        public NepaliDate? Date;          // null only outside the library range
        public string Label = "";
        public string AdLabel = "";
        public string AccessibleName = "";
        public bool InMonth, Hidden, Today, Selected, RangeStart, RangeEnd, InRange, Disabled, Weekend, Focused;
        public int Row, Column;
    }

    internal sealed class WeekdayHeader
    {
        public int Weekday;
        public string Short = "", Long = "";
        public bool Weekend;
    }

    internal sealed class MonthView
    {
        public int Year, Month;
        public string Title = "", AdTitle = "";
        public WeekdayHeader[] Weekdays = new WeekdayHeader[7];
        public DayCell[] Cells = new DayCell[42];
        public bool CanPrevious, CanNext;
    }

    internal sealed class GridItem
    {
        public int Value;            // month 1-12 or year
        public string Label = "";
        public bool Disabled, Selected, Current;
    }

    internal sealed class GridView
    {
        public string Title = "";
        public List<GridItem> Items = new List<GridItem>();
        public bool CanPrevious, CanNext;
        public int Columns;
    }
}
