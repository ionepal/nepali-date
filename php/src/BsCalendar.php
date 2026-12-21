<?php
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)

declare(strict_types=1);

namespace IoNepal\NepaliDate;

/**
 * The BS month table, names, AD conversions and short helper functions.
 *
 * Every date, past and future, follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar
 * standard built on the Surya Siddhanta. The table is frozen: no date will ever change under version 1.0.
 * See https://ionepal.com/surya-dhruva.
 *
 * AD dates given as three integers use the Gregorian calendar from 1582-10-15 and the Julian calendar before it.
 */
final class BsCalendar
{
    /** The calendar standard every date follows (frozen: no date changes under version 1.0). */
    public const CALENDAR_RULE = 'Surya-Dhruva 1.0';
    public const DATA_VERSION = Data::VERSION;
    public const FIRST_YEAR = Data::FIRST_YEAR;
    public const LAST_YEAR = Data::LAST_YEAR;

    public const MONTH_NAMES = [
        'en' => ['Baisakh', 'Jestha', 'Asar', 'Shrawan', 'Bhadra', 'Asoj', 'Kartik', 'Mangsir', 'Poush', 'Magh', 'Falgun', 'Chaitra'],
        'ne' => ['वैशाख', 'जेठ', 'असार', 'साउन', 'भदौ', 'असोज', 'कात्तिक', 'मंसिर', 'पुस', 'माघ', 'फागुन', 'चैत'],
        'hi' => ['वैशाख', 'जेठ', 'असार', 'साउन', 'भदौ', 'असोज', 'कार्तिक', 'मंसिर', 'पुस', 'माघ', 'फागुन', 'चैत'],
    ];
    public const WEEKDAY_NAMES = [
        'en' => ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'],
        'ne' => ['आइतबार', 'सोमबार', 'मङ्गलबार', 'बुधबार', 'बिहीबार', 'शुक्रबार', 'शनिबार'],
        'hi' => ['रविवार', 'सोमवार', 'मंगलवार', 'बुधवार', 'गुरुवार', 'शुक्रवार', 'शनिवार'],
    ];
    public const WEEKDAY_SHORT_NAMES = [
        'en' => ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'],
        'ne' => ['आइत', 'सोम', 'मङ्गल', 'बुध', 'बिही', 'शुक्र', 'शनि'],
        'hi' => ['रवि', 'सोम', 'मंगल', 'बुध', 'गुरु', 'शुक्र', 'शनि'],
    ];

    private const GREGORIAN_START_JDN = 2299161; // AD 1582-10-15

    private const TO_DEVANAGARI = [
        '0' => '०', '1' => '१', '2' => '२', '3' => '३', '4' => '४',
        '5' => '५', '6' => '६', '7' => '७', '8' => '८', '9' => '९',
    ];
    private const TO_ASCII = [
        '०' => '0', '१' => '1', '२' => '2', '३' => '3', '४' => '4',
        '५' => '5', '६' => '6', '७' => '7', '८' => '8', '९' => '9',
    ];

    /** @var list<int>|null day offset of 1 Baisakh of every year from 1 Baisakh FIRST_YEAR, plus the end of the last year */
    private static ?array $yearStart = null;

    private function __construct()
    {
    }

    /** Days in a BS month (1 = Baisakh ... 12 = Chaitra). */
    public static function daysInMonth(int $year, int $month): int
    {
        if ($year < self::FIRST_YEAR || $year > self::LAST_YEAR) {
            throw self::yearError();
        }
        if ($month < 1 || $month > 12) {
            throw new NepaliDateException('BS month must be 1-12');
        }
        $months = Data::MONTHS;
        return 29 + \ord($months[($year - self::FIRST_YEAR) * 12 + $month - 1]) - 48;
    }

    /** Days in a BS year. */
    public static function daysInYear(int $year): int
    {
        self::daysInMonth($year, 1); // validates the year
        $starts = self::yearStarts();
        return $starts[$year - self::FIRST_YEAR + 1] - $starts[$year - self::FIRST_YEAR];
    }

    /** True if the BS date exists in the table (BS 1000-5001); never throws. */
    public static function isValidBs(mixed $year, mixed $month, mixed $day): bool
    {
        if (!\is_int($year) || !\is_int($month) || !\is_int($day)) {
            return false;
        }
        if ($year < self::FIRST_YEAR || $year > self::LAST_YEAR || $month < 1 || $month > 12) {
            return false;
        }
        return $day >= 1 && $day <= self::daysInMonth($year, $month);
    }

    /**
     * AD (Gregorian from 1582-10-15, Julian before) to BS.
     *
     * @return array{0: int, 1: int, 2: int} [year, month, day]
     */
    public static function adToBs(int $year, int $month, int $day): array
    {
        $d = NepaliDate::fromAd($year, $month, $day);
        return [$d->year, $d->month, $d->day];
    }

    /**
     * BS to AD (Gregorian from 1582-10-15, Julian before).
     *
     * @return array{0: int, 1: int, 2: int} [year, month, day]
     */
    public static function bsToAd(int $year, int $month, int $day): array
    {
        return NepaliDate::of($year, $month, $day)->toAd();
    }

    /** JDN of an AD date: Gregorian from 1582-10-15, Julian before. (No validation; keep the year within a few million.) */
    public static function jdnFromAd(int $year, int $month, int $day): int
    {
        $a = self::floorDiv(14 - $month, 12);
        $y = $year + 4800 - $a;
        $m = $month + 12 * $a - 3;
        $greg = $day + self::floorDiv(153 * $m + 2, 5) + 365 * $y + self::floorDiv($y, 4) - self::floorDiv($y, 100)
            + self::floorDiv($y, 400) - 32045;
        if ($greg >= self::GREGORIAN_START_JDN) {
            return $greg;
        }
        return $day + self::floorDiv(153 * $m + 2, 5) + 365 * $y + self::floorDiv($y, 4) - 32083;
    }

    /**
     * AD date of a JDN: Gregorian from 1582-10-15, Julian before.
     *
     * @return array{0: int, 1: int, 2: int} [year, month, day]
     */
    public static function adFromJdn(int $jdn): array
    {
        return self::civilFromJdn($jdn, $jdn >= self::GREGORIAN_START_JDN);
    }

    /** 0 = Sunday ... 6 = Saturday. */
    public static function weekdayOfJdn(int $jdn): int
    {
        return self::mod($jdn + 1, 7);
    }

    /** Writes the ASCII digits 0-9 of the text as Devanagari digits (०-९). */
    public static function toDevanagari(string|int $text): string
    {
        return \strtr((string) $text, self::TO_DEVANAGARI);
    }

    /** Writes the Devanagari digits (०-९) of the text as ASCII digits 0-9. */
    public static function toAsciiDigits(string|int $text): string
    {
        return \strtr((string) $text, self::TO_ASCII);
    }

    // ---- internal helpers, shared with NepaliDate -------------------------------------------------

    /**
     * @internal
     * @return list<int>
     */
    public static function yearStarts(): array
    {
        if (self::$yearStart === null) {
            $months = Data::MONTHS;
            $count = self::LAST_YEAR - self::FIRST_YEAR + 1;
            $starts = [];
            $acc = 0;
            for ($y = 0; $y < $count; $y++) {
                $starts[] = $acc;
                $base = $y * 12;
                for ($m = 0; $m < 12; $m++) {
                    $acc += 29 + \ord($months[$base + $m]) - 48;
                }
            }
            $starts[] = $acc;
            self::$yearStart = $starts;
        }
        return self::$yearStart;
    }

    /** @internal First JDN in the table (BS 1000-01-01). */
    public static function minJdn(): int
    {
        return Data::ANCHOR_JDN;
    }

    /** @internal Last JDN in the table (last day of BS 5001). */
    public static function maxJdn(): int
    {
        $starts = self::yearStarts();
        return Data::ANCHOR_JDN + $starts[\count($starts) - 1] - 1;
    }

    /** @internal True if the AD date exists (Gregorian from 1582-10-15, Julian before). */
    public static function isValidAd(mixed $year, mixed $month, mixed $day): bool
    {
        if (!\is_int($year) || !\is_int($month) || !\is_int($day)) {
            return false;
        }
        // the year bound only keeps the integer arithmetic far from overflow; BS covers AD 943-4945
        if ($month < 1 || $month > 12 || $day < 1 || $day > 31 || $year < -1000000 || $year > 1000000) {
            return false;
        }
        return self::adFromJdn(self::jdnFromAd($year, $month, $day)) === [$year, $month, $day];
    }

    /** @internal JDN of a proleptic Gregorian date (what PHP's DateTime uses). */
    public static function jdnFromProlepticGregorian(int $year, int $month, int $day): int
    {
        $a = self::floorDiv(14 - $month, 12);
        $y = $year + 4800 - $a;
        $m = $month + 12 * $a - 3;
        return $day + self::floorDiv(153 * $m + 2, 5) + 365 * $y + self::floorDiv($y, 4) - self::floorDiv($y, 100)
            + self::floorDiv($y, 400) - 32045;
    }

    /**
     * @internal Proleptic Gregorian date of a JDN (what PHP's DateTime uses).
     * @return array{0: int, 1: int, 2: int}
     */
    public static function prolepticGregorianFromJdn(int $jdn): array
    {
        return self::civilFromJdn($jdn, true);
    }

    /** @internal Language check: 'en', 'ne' or 'hi'. */
    public static function lang(mixed $lang): string
    {
        if ($lang === 'en' || $lang === 'ne' || $lang === 'hi') {
            return $lang;
        }
        $shown = \is_scalar($lang) ? (string) $lang : \get_debug_type($lang);
        throw new NepaliDateException("Language must be en, ne or hi, not {$shown}");
    }

    /** @internal Division rounded down (PHP's intdiv() rounds toward zero). */
    public static function floorDiv(int $a, int $b): int
    {
        $q = \intdiv($a, $b);
        if ($a % $b !== 0 && (($a < 0) !== ($b < 0))) {
            $q--;
        }
        return $q;
    }

    /** @internal Remainder with the sign of the divisor (PHP's % keeps the sign of the dividend). */
    public static function mod(int $a, int $b): int
    {
        $r = $a % $b;
        if ($r !== 0 && (($r < 0) !== ($b < 0))) {
            $r += $b;
        }
        return $r;
    }

    /** @internal */
    public static function yearError(): NepaliDateException
    {
        return new NepaliDateException('BS year must be ' . self::FIRST_YEAR . '-' . self::LAST_YEAR);
    }

    /** @internal */
    public static function rangeError(): NepaliDateException
    {
        return new NepaliDateException('Date outside BS ' . self::FIRST_YEAR . '-' . self::LAST_YEAR);
    }

    /** @return array{0: int, 1: int, 2: int} */
    private static function civilFromJdn(int $jdn, bool $gregorian): array
    {
        $b = 0;
        if ($gregorian) {
            $a = $jdn + 32044;
            $b = self::floorDiv(4 * $a + 3, 146097);
            $c = $a - self::floorDiv(146097 * $b, 4);
        } else {
            $c = $jdn + 32082;
        }
        $d = self::floorDiv(4 * $c + 3, 1461);
        $e = $c - self::floorDiv(1461 * $d, 4);
        $m = self::floorDiv(5 * $e + 2, 153);
        return [
            100 * $b + $d - 4800 + self::floorDiv($m, 10),
            $m + 3 - 12 * self::floorDiv($m, 10),
            $e - self::floorDiv(153 * $m + 2, 5) + 1,
        ];
    }
}
