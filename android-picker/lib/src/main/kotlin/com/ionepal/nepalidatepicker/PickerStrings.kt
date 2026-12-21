// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The words of the picker in English, Nepali and Hindi. Pure Kotlin.
//
// The same words are in the string resources (res/values, values-ne, values-hi), which are what the pickers read,
// so an app can override any of them. This built-in copy is used when the resources of the chosen language are
// not installed (an app bundle can split languages out), and a unit test checks that both copies are the same.
package com.ionepal.nepalidatepicker

internal data class PickerStrings(
    val language: String,
    val today: String,
    val todayMarker: String,
    val clear: String,
    val cancel: String,
    val ok: String,
    val previousMonth: String,
    val nextMonth: String,
    val previousYear: String,
    val nextYear: String,
    val previousYears: String,
    val nextYears: String,
    val chooseMonth: String,
    val chooseYear: String,
    val chooseDate: String,
    val openCalendar: String,
    val rangeStart: String,
    val rangeEnd: String,
    val placeholder: String,
    val invalidDate: String,
    val dateNotAllowed: String,
) {
    /** Resource name → text, in the order of strings.xml. */
    fun toResourceMap(): Map<String, String> = linkedMapOf(
        "np_lang_code" to language,
        "np_today" to today,
        "np_today_marker" to todayMarker,
        "np_clear" to clear,
        "np_cancel" to cancel,
        "np_ok" to ok,
        "np_previous_month" to previousMonth,
        "np_next_month" to nextMonth,
        "np_previous_year" to previousYear,
        "np_next_year" to nextYear,
        "np_previous_years" to previousYears,
        "np_next_years" to nextYears,
        "np_choose_month" to chooseMonth,
        "np_choose_year" to chooseYear,
        "np_choose_date" to chooseDate,
        "np_open_calendar" to openCalendar,
        "np_range_start" to rangeStart,
        "np_range_end" to rangeEnd,
        "np_placeholder" to placeholder,
        "np_invalid_date" to invalidDate,
        "np_date_not_allowed" to dateNotAllowed,
    )

    companion object {
        private val EN = PickerStrings(
            language = "en",
            today = "Today",
            todayMarker = "today",
            clear = "Clear",
            cancel = "Cancel",
            ok = "OK",
            previousMonth = "Previous month",
            nextMonth = "Next month",
            previousYear = "Previous year",
            nextYear = "Next year",
            previousYears = "Previous years",
            nextYears = "Next years",
            chooseMonth = "Choose month",
            chooseYear = "Choose year",
            chooseDate = "Choose date",
            openCalendar = "Open calendar",
            rangeStart = "start of range",
            rangeEnd = "end of range",
            placeholder = "yyyy-mm-dd",
            invalidDate = "Not a valid date",
            dateNotAllowed = "This date cannot be chosen",
        )

        private val NE = PickerStrings(
            language = "ne",
            today = "आज",
            todayMarker = "आज",
            clear = "हटाउनुहोस्",
            cancel = "रद्द गर्नुहोस्",
            ok = "ठीक छ",
            previousMonth = "अघिल्लो महिना",
            nextMonth = "अर्को महिना",
            previousYear = "अघिल्लो वर्ष",
            nextYear = "अर्को वर्ष",
            previousYears = "अघिल्ला वर्षहरू",
            nextYears = "अर्का वर्षहरू",
            chooseMonth = "महिना छान्नुहोस्",
            chooseYear = "वर्ष छान्नुहोस्",
            chooseDate = "मिति छान्नुहोस्",
            openCalendar = "पात्रो खोल्नुहोस्",
            rangeStart = "सुरु मिति",
            rangeEnd = "अन्तिम मिति",
            placeholder = "वर्ष-महिना-गते",
            invalidDate = "मान्य मिति होइन",
            dateNotAllowed = "यो मिति छान्न मिल्दैन",
        )

        private val HI = PickerStrings(
            language = "hi",
            today = "आज",
            todayMarker = "आज",
            clear = "साफ़ करें",
            cancel = "रद्द करें",
            ok = "ठीक है",
            previousMonth = "पिछला महीना",
            nextMonth = "अगला महीना",
            previousYear = "पिछला वर्ष",
            nextYear = "अगला वर्ष",
            previousYears = "पिछले वर्ष",
            nextYears = "अगले वर्ष",
            chooseMonth = "महीना चुनें",
            chooseYear = "वर्ष चुनें",
            chooseDate = "तिथि चुनें",
            openCalendar = "कैलेंडर खोलें",
            rangeStart = "आरंभ तिथि",
            rangeEnd = "अंतिम तिथि",
            placeholder = "वर्ष-माह-दिन",
            invalidDate = "मान्य तिथि नहीं है",
            dateNotAllowed = "यह तिथि नहीं चुनी जा सकती",
        )

        /** The built-in words of a language ("en", "ne" or "hi"). */
        fun builtIn(language: String): PickerStrings = when (language) {
            "en" -> EN
            "ne" -> NE
            "hi" -> HI
            else -> throw IllegalArgumentException("language must be en, ne or hi, not $language")
        }
    }
}
