# ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)
"""ionepal Nepali Date: Bikram Sambat (BS) dates for Python, BS 1000-5001, standard library only.

    >>> from ionepal_nepali_date import NepaliDate
    >>> d = NepaliDate.from_ad(2025, 4, 14)
    >>> str(d)
    '2082-01-01'
    >>> d.format("d MMMM yyyy, EEEE", "ne")
    '१ वैशाख २०८२, सोमबार'

Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
See https://ionepal.com/surya-dhruva.

``weekday`` is 0 = Sunday ... 6 = Saturday (Python's own ``datetime.date.weekday()`` is 0 = Monday).
"""

from ._core import (
    CALENDAR_RULE,
    DATA_VERSION,
    FIRST_YEAR,
    LAST_YEAR,
    MONTH_NAMES,
    WEEKDAY_NAMES,
    WEEKDAY_SHORT_NAMES,
    NepaliDate,
    NepaliDateError,
    NepaliPeriod,
    ad_from_jdn,
    ad_to_bs,
    bs_to_ad,
    days_in_month,
    days_in_year,
    is_valid_bs,
    jdn_from_ad,
    to_ascii_digits,
    to_devanagari,
    weekday_of_jdn,
)

__version__ = "1.0.0"

__all__ = [
    "CALENDAR_RULE",
    "DATA_VERSION",
    "FIRST_YEAR",
    "LAST_YEAR",
    "MONTH_NAMES",
    "WEEKDAY_NAMES",
    "WEEKDAY_SHORT_NAMES",
    "NepaliDate",
    "NepaliDateError",
    "NepaliPeriod",
    "ad_to_bs",
    "bs_to_ad",
    "days_in_month",
    "days_in_year",
    "is_valid_bs",
    "to_devanagari",
    "to_ascii_digits",
    "jdn_from_ad",
    "ad_from_jdn",
    "weekday_of_jdn",
    "__version__",
]
