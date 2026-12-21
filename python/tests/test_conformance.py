# ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)
"""Runs the shared conformance vectors (../../conformance/vectors.json) that every ionepal library must pass.

Run from libraries/python:  python -m unittest discover -s tests -v
"""

import copy
import json
import os
import pickle
import sys
import unittest
from datetime import date, datetime, timedelta, timezone

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "src"))

from ionepal_nepali_date import (  # noqa: E402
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
    ad_to_bs,
    bs_to_ad,
    days_in_month,
    days_in_year,
    is_valid_bs,
    to_ascii_digits,
    to_devanagari,
)

with open(os.path.join(HERE, "..", "..", "conformance", "vectors.json"), encoding="utf-8") as fh:
    V = json.load(fh)


def P(text):
    return NepaliDate.parse(text)


def iso(t):
    return "{:04d}-{:02d}-{:02d}".format(*t)


def as_lists(names):
    return {k: list(v) for k, v in names.items()}


class ConformanceTest(unittest.TestCase):
    def run_list(self, items, f):
        for v in items:
            with self.subTest(v=v):
                if v.get("error"):
                    with self.assertRaises(NepaliDateError):
                        f(P(v["date"]), v["n"])
                else:
                    self.assertEqual(str(f(P(v["date"]), v["n"])), v["result"])

    def test_data_and_names(self):
        self.assertEqual(DATA_VERSION, V["version"])
        self.assertEqual([FIRST_YEAR, LAST_YEAR], [V["firstYear"], V["lastYear"]])
        self.assertEqual(CALENDAR_RULE, "Surya-Dhruva 1.0")
        if "rule" in V:
            self.assertEqual(CALENDAR_RULE, V["rule"])
        self.assertEqual(str(NepaliDate.MIN), V["min"])
        self.assertEqual(str(NepaliDate.MAX), V["max"])
        self.assertEqual(as_lists(MONTH_NAMES), V["names"]["months"])
        self.assertEqual(as_lists(WEEKDAY_NAMES), V["names"]["weekdays"])
        self.assertEqual(as_lists(WEEKDAY_SHORT_NAMES), V["names"]["weekdaysShort"])

    def test_every_year_start(self):
        starts = V["yearStartJdn"]
        self.assertEqual(len(starts), LAST_YEAR - FIRST_YEAR + 2)
        for i, j in enumerate(starts):
            if i < len(starts) - 1:
                self.assertEqual(NepaliDate.of(V["firstYear"] + i, 1, 1).to_jdn(), j, i)
            else:
                self.assertEqual(NepaliDate.MAX.to_jdn() + 1, j)

    def test_conversions(self):
        for v in V["conversions"]:
            with self.subTest(v=v):
                d = P(v["bs"])
                y, m, dd = (int(x) for x in v["ad"].split("-"))
                self.assertEqual(d.to_jdn(), v["jdn"])
                self.assertEqual(iso(d.to_ad()), v["ad"])
                self.assertEqual(str(NepaliDate.from_ad(y, m, dd)), v["bs"])
                self.assertEqual(str(NepaliDate.from_jdn(v["jdn"])), v["bs"])
                self.assertEqual(
                    [d.weekday, d.day_of_year, d.length_of_month(), d.length_of_year()],
                    [v["weekday"], v["dayOfYear"], v["lengthOfMonth"], v["lengthOfYear"]],
                )
                # the native date type keeps the same day
                self.assertEqual(NepaliDate.from_date(d.to_date()), d)
        for y, m, d in V["invalidBs"]:
            with self.subTest(bs=(y, m, d)):
                self.assertFalse(NepaliDate.is_valid(y, m, d))
                with self.assertRaises(NepaliDateError):
                    NepaliDate.of(y, m, d)
        for y, m, d in V["invalidAd"]:
            with self.subTest(ad=(y, m, d)):
                with self.assertRaises(NepaliDateError):
                    NepaliDate.from_ad(y, m, d)

    def test_arithmetic(self):
        self.run_list(V["plusDays"], lambda d, n: d.plus_days(n))
        self.run_list(V["plusMonths"], lambda d, n: d.plus_months(n))
        self.run_list(V["plusYears"], lambda d, n: d.plus_years(n))
        self.run_list(V["withMonth"], lambda d, n: d.with_month(n))
        self.run_list(V["withYear"], lambda d, n: d.with_year(n))

    def test_periods(self):
        for v in V["period"]:
            with self.subTest(v=v):
                a, b = P(v["from"]), P(v["to"])
                p = a.period_until(b)
                self.assertEqual(
                    [p.years, p.months, p.days, a.days_until(b), a.months_until(b), a.years_until(b)],
                    [v["years"], v["months"], v["days"], v["daysUntil"], v["monthsUntil"], v["yearsUntil"]],
                )

    def test_fiscal_year(self):
        for v in V["fiscal"]:
            with self.subTest(v=v):
                if "fiscalYearStart" in v:
                    self.assertEqual(str(NepaliDate.fiscal_year_start(v["fiscalYearStart"])), v["start"])
                    self.assertEqual(str(NepaliDate.fiscal_year_end(v["fiscalYearStart"])), v["end"])
                    continue
                d = P(v["date"])
                self.assertEqual(
                    [d.fiscal_year, d.fiscal_quarter, d.fiscal_year_label("en"), d.fiscal_year_label("ne")],
                    [v["fiscalYear"], v["fiscalQuarter"], v["labelEn"], v["labelNe"]],
                )

    def test_format_and_parse(self):
        for v in V["format"]:
            with self.subTest(v=v):
                if v.get("error"):
                    with self.assertRaises(NepaliDateError):
                        P(v["date"]).format(v["pattern"], v["lang"])
                else:
                    self.assertEqual(P(v["date"]).format(v["pattern"], v["lang"]), v["result"])
        for v in V["parse"]:
            with self.subTest(v=v):
                if v.get("error"):
                    with self.assertRaises(NepaliDateError):
                        NepaliDate.parse(v["text"])
                else:
                    self.assertEqual(str(NepaliDate.parse(v["text"])), v["result"])

    def test_month_grid(self):
        for v in V["monthGrid"]:
            with self.subTest(v=v):
                grid = NepaliDate.month_grid(v["year"], v["month"])
                self.assertEqual([[c.day if c is not None else 0 for c in w] for w in grid], v["weeks"])


class HandWrittenTest(unittest.TestCase):
    def test_known_day(self):
        d = NepaliDate(2082, 1, 1)
        self.assertEqual(d.to_jdn(), 2460780)
        self.assertEqual(d.to_ad(), (2025, 4, 14))
        self.assertEqual(d.to_date(), date(2025, 4, 14))
        self.assertEqual(NepaliDate.from_date(date(2025, 4, 14)), d)
        self.assertEqual(NepaliDate.from_date(datetime(2025, 4, 14, 23, 59)), d)
        self.assertEqual(d.weekday, 1)  # Monday, counted from Sunday = 0
        self.assertEqual(date(2025, 4, 14).weekday(), 0)  # Python's own count starts at Monday = 0
        self.assertEqual(d.weekday_name(), "Monday")
        self.assertEqual(d.weekday_name("ne"), "सोमबार")
        self.assertEqual(d.month_name("ne"), "वैशाख")
        self.assertEqual(d.format("d MMMM yyyy, EEEE", "ne"), "१ वैशाख २०८२, सोमबार")
        self.assertEqual("{:yyyy/MM/dd}".format(d), "2082/01/01")
        self.assertEqual(ad_to_bs(2025, 4, 14), (2082, 1, 1))
        self.assertEqual(bs_to_ad(2082, 1, 1), (2025, 4, 14))
        self.assertEqual(days_in_year(2082), sum(days_in_month(2082, m) for m in range(1, 13)))

    def test_julian_before_1582(self):
        # Three integers use the Julian calendar before 1582-10-15; datetime.date is proleptic Gregorian.
        self.assertEqual(NepaliDate.from_ad(1582, 10, 4).plus_days(1), NepaliDate.from_ad(1582, 10, 15))
        self.assertEqual(NepaliDate.from_date(date(1582, 10, 14)), NepaliDate.from_ad(1582, 10, 4))
        self.assertEqual(NepaliDate.MIN.to_date().toordinal() + 1721425, NepaliDate.MIN.to_jdn())
        self.assertEqual(NepaliDate.MAX.to_date().toordinal() + 1721425, NepaliDate.MAX.to_jdn())

    def test_today(self):
        utc = timezone.utc
        first = NepaliDate(2082, 1, 1)
        self.assertEqual(NepaliDate.today(datetime(2025, 4, 13, 18, 15, tzinfo=utc)), first)
        self.assertEqual(NepaliDate.today(datetime(2025, 4, 13, 18, 14, 59, tzinfo=utc)), first.minus_days(1))
        self.assertEqual(NepaliDate.today(datetime(2025, 4, 14, 0, 0, tzinfo=timezone(timedelta(hours=5, minutes=45)))), first)
        self.assertEqual(NepaliDate.today(datetime(2025, 4, 13, 18, 15)), first)  # naive = UTC
        self.assertIsInstance(NepaliDate.today(), NepaliDate)

    def test_value_behaviour(self):
        a, b = NepaliDate(2082, 1, 1), NepaliDate.parse("२०८२-०१-०१")
        self.assertEqual(a, b)
        self.assertEqual(hash(a), hash(b))
        self.assertEqual(len({a, b, a.plus_days(1)}), 2)
        self.assertTrue(a < a + 1 <= a + 1 > a >= b)
        self.assertEqual(sorted([a + 5, a, a - 3]), [a - 3, a, a + 5])
        self.assertEqual((a + 40) - a, 40)
        self.assertEqual(1 + a, a.plus_days(1))
        self.assertEqual(a.compare_to(a + 1), -1)
        self.assertEqual(a.compare_to(b), 0)
        self.assertTrue(a.equals(b) and a.is_before(a + 1) and (a + 1).is_after(a))
        self.assertNotEqual(a, "2082-01-01")
        self.assertEqual(repr(a), "NepaliDate(2082, 1, 1)")
        self.assertEqual(str(a), "2082-01-01")
        self.assertEqual(pickle.loads(pickle.dumps(a)), a)
        self.assertEqual(copy.deepcopy(a), a)
        with self.assertRaises(AttributeError):
            a.year = 2000  # type: ignore[misc]
        with self.assertRaises(AttributeError):
            a._d = 5  # type: ignore[misc]
        with self.assertRaises(TypeError):
            a + 1.5  # type: ignore[operator]
        with self.assertRaises(TypeError):
            a.days_until("2082-01-01")  # type: ignore[arg-type]

    def test_clamping_and_errors(self):
        d = NepaliDate.parse("2081-02-32")  # Jestha 2081 has 32 days, Asar 2081 has 31
        self.assertEqual(d.plus_months(1), NepaliDate(2081, 3, 31))
        self.assertEqual(d.with_day(1), NepaliDate(2081, 2, 1))
        self.assertEqual(d.first_day_of_month(), NepaliDate(2081, 2, 1))
        self.assertEqual(d.last_day_of_month(), d)
        self.assertEqual(d.first_day_of_year(), NepaliDate(2081, 1, 1))
        self.assertEqual(d.last_day_of_year(), NepaliDate(2081, 12, 31))
        self.assertEqual(d.plus_weeks(2).minus_weeks(2), d)
        self.assertEqual(d.plus_years(3).minus_years(3), d)
        self.assertEqual(NepaliDate(2082, 1, 1).period_until(NepaliDate(2081, 1, 1)), NepaliPeriod(-1, 0, 0))
        self.assertFalse(is_valid_bs(True, 1, 1))
        self.assertFalse(is_valid_bs(2082.0, 1, 1))
        self.assertFalse(NepaliDate.is_valid("2082", 1, 1))
        for bad in (lambda: d.plus_days(1.0), lambda: d.plus_months(True), lambda: d.with_day(40),
                    lambda: d.with_month(13), lambda: d.with_year(999), lambda: d.format("yyyy", "fr"),
                    lambda: d.month_name("xx"), lambda: NepaliDate.from_jdn(0), lambda: NepaliDate.from_date("2025-04-14"),
                    lambda: NepaliDate.fiscal_year_end(5001), lambda: NepaliDate.month_grid(2082, 13)):
            with self.assertRaises(NepaliDateError):
                bad()
        self.assertTrue(issubclass(NepaliDateError, ValueError))

    def test_digits_and_grid(self):
        self.assertEqual(to_devanagari("2082-01-01"), "२०८२-०१-०१")
        self.assertEqual(to_ascii_digits("२०८२/८३"), "2082/83")
        self.assertEqual(to_devanagari(2082), "२०८२")
        for y in (1000, 2082, 5001):
            for m in range(1, 13):
                grid = NepaliDate.month_grid(y, m)
                self.assertIn(len(grid), (5, 6))
                days = [c for w in grid for c in w if c is not None]
                self.assertEqual([c.day for c in days], list(range(1, days_in_month(y, m) + 1)))
                self.assertTrue(all(c.weekday == i for w in grid for i, c in enumerate(w) if c is not None))


if __name__ == "__main__":
    unittest.main()
