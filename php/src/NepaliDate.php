<?php
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)

declare(strict_types=1);

namespace IoNepal\NepaliDate;

/**
 * An immutable Bikram Sambat date, BS 1000-01-01 ... 5001-12-30.
 *
 * Read the parts from the readonly properties $year, $month (1 = Baisakh ... 12 = Chaitra) and $day.
 * weekday() counts 0 = Sunday ... 6 = Saturday. Every invalid date or out-of-range result throws
 * NepaliDateException.
 */
final class NepaliDate implements \JsonSerializable, \Stringable
{
    public const MONTH_NAMES = BsCalendar::MONTH_NAMES;
    public const WEEKDAY_NAMES = BsCalendar::WEEKDAY_NAMES;
    public const WEEKDAY_SHORT_NAMES = BsCalendar::WEEKDAY_SHORT_NAMES;

    /** Nepal Standard Time: UTC + 5:45, in seconds. */
    private const NST_OFFSET_SECONDS = (5 * 60 + 45) * 60;
    /** The Unix epoch day as a JDN. */
    private const UNIX_EPOCH_JDN = 2440588;
    /** Bounds that keep the integer arithmetic far from overflow; any step beyond them leaves BS 1000-5001. */
    private const MAX_WEEKS = 10000000;
    private const MAX_MONTHS = 1000000;
    private const MAX_YEARS = 100000;

    public readonly int $year;
    public readonly int $month;
    public readonly int $day;
    private readonly int $jdn;

    private static ?NepaliDate $min = null;
    private static ?NepaliDate $max = null;

    /** Validates; throws NepaliDateException if the date does not exist. Same as NepaliDate::of(). */
    public function __construct(int $year, int $month, int $day)
    {
        if (!BsCalendar::isValidBs($year, $month, $day)) {
            if ($year < BsCalendar::FIRST_YEAR || $year > BsCalendar::LAST_YEAR) {
                throw BsCalendar::yearError();
            }
            throw new NepaliDateException("BS {$year}-{$month}-{$day} does not exist");
        }
        $off = BsCalendar::yearStarts()[$year - BsCalendar::FIRST_YEAR];
        for ($m = 1; $m < $month; $m++) {
            $off += BsCalendar::daysInMonth($year, $m);
        }
        $this->year = $year;
        $this->month = $month;
        $this->day = $day;
        $this->jdn = Data::ANCHOR_JDN + $off + $day - 1;
    }

    // ---- creating ---------------------------------------------------------------------------------

    public static function of(int $year, int $month, int $day): self
    {
        return new self($year, $month, $day);
    }

    /** True if the BS date exists; never throws (non-integers give false). */
    public static function isValid(mixed $year, mixed $month, mixed $day): bool
    {
        return BsCalendar::isValidBs($year, $month, $day);
    }

    /** From a Julian Day Number. */
    public static function fromJdn(int $jdn): self
    {
        if ($jdn < BsCalendar::minJdn() || $jdn > BsCalendar::maxJdn()) {
            throw BsCalendar::rangeError();
        }
        $starts = BsCalendar::yearStarts();
        $off = $jdn - Data::ANCHOR_JDN;
        $lo = 0;
        $hi = BsCalendar::LAST_YEAR - BsCalendar::FIRST_YEAR;
        while ($lo < $hi) {
            $mid = ($lo + $hi + 1) >> 1;
            if ($starts[$mid] <= $off) {
                $lo = $mid;
            } else {
                $hi = $mid - 1;
            }
        }
        $year = BsCalendar::FIRST_YEAR + $lo;
        $rest = $off - $starts[$lo];
        $month = 1;
        while ($rest >= BsCalendar::daysInMonth($year, $month)) {
            $rest -= BsCalendar::daysInMonth($year, $month);
            $month++;
        }
        return new self($year, $month, $rest + 1);
    }

    /** From an AD date given as three integers: Gregorian from 1582-10-15, Julian before. */
    public static function fromAd(int $year, int $month, int $day): self
    {
        if (!BsCalendar::isValidAd($year, $month, $day)) {
            throw new NepaliDateException("AD {$year}-{$month}-{$day} does not exist");
        }
        return self::fromJdn(BsCalendar::jdnFromAd($year, $month, $day));
    }

    /**
     * From the calendar date of a DateTime (in its own time zone; the time of day is ignored), by day count.
     *
     * PHP's DateTime uses the proleptic Gregorian calendar, so before 1582-10-15 its labels differ from
     * fromAd() (which uses the Julian calendar there); the physical day is the same.
     */
    public static function fromDateTime(\DateTimeInterface $dateTime): self
    {
        $year = (int) $dateTime->format('Y');
        $month = (int) $dateTime->format('n');
        $day = (int) $dateTime->format('j');
        if ($year < -1000000 || $year > 1000000) {
            throw BsCalendar::rangeError();
        }
        return self::fromJdn(BsCalendar::jdnFromProlepticGregorian($year, $month, $day));
    }

    /** Today in Nepal: UTC + 5:45. $now (for tests) is any moment; only its instant is used. */
    public static function today(?\DateTimeInterface $now = null): self
    {
        $seconds = $now === null ? \time() : $now->getTimestamp();
        return self::fromJdn(BsCalendar::floorDiv($seconds + self::NST_OFFSET_SECONDS, 86400) + self::UNIX_EPOCH_JDN);
    }

    /** yyyy-MM-dd, yyyy/MM/dd or yyyy.MM.dd; month and day 1 or 2 digits; ASCII or Devanagari digits. */
    public static function parse(string $text): self
    {
        // the whitespace set of JavaScript's \s, written out so that parsing is identical in every language
        $ws = '[\t\n\x{0B}\f\r \x{A0}\x{1680}\x{2000}-\x{200A}\x{2028}\x{2029}\x{202F}\x{205F}\x{3000}\x{FEFF}]';
        $pattern = '/^' . $ws . '*([0-9]{4})([-\/.])([0-9]{1,2})\2([0-9]{1,2})' . $ws . '*$/uD';
        if (\preg_match($pattern, BsCalendar::toAsciiDigits($text), $m) !== 1) {
            throw new NepaliDateException("Not a BS date: {$text}");
        }
        return new self((int) $m[1], (int) $m[3], (int) $m[4]);
    }

    /** BS 1000-01-01. */
    public static function min(): self
    {
        return self::$min ??= self::fromJdn(BsCalendar::minJdn());
    }

    /** The last day of BS 5001. */
    public static function max(): self
    {
        return self::$max ??= self::fromJdn(BsCalendar::maxJdn());
    }

    // ---- reading ----------------------------------------------------------------------------------

    /** 0 = Sunday ... 6 = Saturday (note: PHP's date('w') counts the same way, date('N') does not). */
    public function weekday(): int
    {
        return BsCalendar::mod($this->jdn + 1, 7);
    }

    /** 1-based day of the BS year. */
    public function dayOfYear(): int
    {
        return $this->jdn - (Data::ANCHOR_JDN + BsCalendar::yearStarts()[$this->year - BsCalendar::FIRST_YEAR]) + 1;
    }

    public function lengthOfMonth(): int
    {
        return BsCalendar::daysInMonth($this->year, $this->month);
    }

    public function lengthOfYear(): int
    {
        return BsCalendar::daysInYear($this->year);
    }

    public function toJdn(): int
    {
        return $this->jdn;
    }

    /**
     * AD date: Gregorian from 1582-10-15, Julian before.
     *
     * @return array{0: int, 1: int, 2: int} [year, month, day]
     */
    public function toAd(): array
    {
        return BsCalendar::adFromJdn($this->jdn);
    }

    /** The same day at 00:00 in the given time zone (default UTC), by day count (proleptic Gregorian). */
    public function toDateTimeImmutable(?\DateTimeZone $timezone = null): \DateTimeImmutable
    {
        [$y, $m, $d] = BsCalendar::prolepticGregorianFromJdn($this->jdn);
        return (new \DateTimeImmutable('now', $timezone ?? new \DateTimeZone('UTC')))
            ->setDate($y, $m, $d)
            ->setTime(0, 0, 0, 0);
    }

    /** ISO form yyyy-MM-dd with ASCII digits. */
    public function __toString(): string
    {
        return self::pad($this->year, 4) . '-' . self::pad($this->month, 2) . '-' . self::pad($this->day, 2);
    }

    /** JSON: the ISO string. */
    public function jsonSerialize(): string
    {
        return $this->__toString();
    }

    // ---- arithmetic (every method returns a new date) ---------------------------------------------

    public function plusDays(int $n): self
    {
        if ($n > BsCalendar::maxJdn() - $this->jdn || $n < BsCalendar::minJdn() - $this->jdn) {
            throw BsCalendar::rangeError();
        }
        return self::fromJdn($this->jdn + $n);
    }

    public function minusDays(int $n): self
    {
        return $this->plusDays(self::negate($n));
    }

    public function plusWeeks(int $n): self
    {
        if ($n > self::MAX_WEEKS || $n < -self::MAX_WEEKS) {
            throw BsCalendar::rangeError();
        }
        return $this->plusDays(7 * $n);
    }

    public function minusWeeks(int $n): self
    {
        return $this->plusWeeks(self::negate($n));
    }

    /** Moves the month; a day that does not exist in the new month becomes its last day. */
    public function plusMonths(int $n): self
    {
        if ($n > self::MAX_MONTHS || $n < -self::MAX_MONTHS) {
            throw BsCalendar::rangeError();
        }
        $total = $this->year * 12 + ($this->month - 1) + $n;
        $y = BsCalendar::floorDiv($total, 12);
        $m = BsCalendar::mod($total, 12) + 1;
        if ($y < BsCalendar::FIRST_YEAR || $y > BsCalendar::LAST_YEAR) {
            throw BsCalendar::rangeError();
        }
        return new self($y, $m, \min($this->day, BsCalendar::daysInMonth($y, $m)));
    }

    public function minusMonths(int $n): self
    {
        return $this->plusMonths(self::negate($n));
    }

    /** Same as plusMonths(12 * n). */
    public function plusYears(int $n): self
    {
        if ($n > self::MAX_YEARS || $n < -self::MAX_YEARS) {
            throw BsCalendar::rangeError();
        }
        return $this->plusMonths(12 * $n);
    }

    public function minusYears(int $n): self
    {
        return $this->plusYears(self::negate($n));
    }

    /** Same year and month; throws if the day does not exist. */
    public function withDay(int $day): self
    {
        return new self($this->year, $this->month, $day);
    }

    /** Day clamped to the last day of the new month. */
    public function withMonth(int $month): self
    {
        if ($month < 1 || $month > 12) {
            throw new NepaliDateException('BS month must be 1-12');
        }
        return new self($this->year, $month, \min($this->day, BsCalendar::daysInMonth($this->year, $month)));
    }

    /** Day clamped to the last day of the month in the new year. */
    public function withYear(int $year): self
    {
        if ($year < BsCalendar::FIRST_YEAR || $year > BsCalendar::LAST_YEAR) {
            throw BsCalendar::yearError();
        }
        return new self($year, $this->month, \min($this->day, BsCalendar::daysInMonth($year, $this->month)));
    }

    public function firstDayOfMonth(): self
    {
        return new self($this->year, $this->month, 1);
    }

    public function lastDayOfMonth(): self
    {
        return new self($this->year, $this->month, $this->lengthOfMonth());
    }

    public function firstDayOfYear(): self
    {
        return new self($this->year, 1, 1);
    }

    public function lastDayOfYear(): self
    {
        return new self($this->year, 12, BsCalendar::daysInMonth($this->year, 12));
    }

    // ---- comparing and differences ----------------------------------------------------------------

    /** -1, 0 or 1. */
    public function compareTo(NepaliDate $other): int
    {
        return $this->jdn <=> $other->jdn;
    }

    public function equals(mixed $other): bool
    {
        return $other instanceof NepaliDate && $other->jdn === $this->jdn;
    }

    public function isBefore(NepaliDate $other): bool
    {
        return $this->jdn < $other->jdn;
    }

    public function isAfter(NepaliDate $other): bool
    {
        return $this->jdn > $other->jdn;
    }

    /** $end minus this date in days (negative if $end is earlier). */
    public function daysUntil(NepaliDate $end): int
    {
        return $end->jdn - $this->jdn;
    }

    /** Years, months and days from this date to $end, counted like an age. */
    public function periodUntil(NepaliDate $end): NepaliPeriod
    {
        if ($end->jdn < $this->jdn) {
            $p = $end->periodUntil($this);
            return new NepaliPeriod(-$p->years, -$p->months, -$p->days);
        }
        $total = ($end->year * 12 + $end->month) - ($this->year * 12 + $this->month);
        if ($end->day < $this->day) {
            $total -= 1;
        }
        $days = $end->jdn - $this->plusMonths($total)->jdn;
        return new NepaliPeriod(BsCalendar::floorDiv($total, 12), BsCalendar::mod($total, 12), $days);
    }

    public function monthsUntil(NepaliDate $end): int
    {
        $p = $this->periodUntil($end);
        return $p->years * 12 + $p->months;
    }

    public function yearsUntil(NepaliDate $end): int
    {
        return $this->periodUntil($end)->years;
    }

    // ---- Nepal fiscal year (1 Shrawan - last day of Asar) -----------------------------------------

    public function fiscalYear(): int
    {
        return $this->month >= 4 ? $this->year : $this->year - 1;
    }

    /** Shrawan-Asoj = 1, Kartik-Poush = 2, Magh-Chaitra = 3, Baisakh-Asar = 4. */
    public function fiscalQuarter(): int
    {
        return $this->month >= 4 ? \intdiv($this->month - 4, 3) + 1 : 4;
    }

    /** "2082/83"; Devanagari digits for 'ne' and 'hi'. */
    public function fiscalYearLabel(string $lang = 'en'): string
    {
        $fy = $this->fiscalYear();
        $label = $fy . '/' . self::pad(($fy + 1) % 100, 2);
        return BsCalendar::lang($lang) === 'en' ? $label : BsCalendar::toDevanagari($label);
    }

    /** 1 Shrawan of the fiscal year. */
    public static function fiscalYearStart(int $fiscalYear): self
    {
        return new self($fiscalYear, 4, 1);
    }

    /** The last day of Asar of the year after the fiscal year. */
    public static function fiscalYearEnd(int $fiscalYear): self
    {
        if ($fiscalYear < BsCalendar::FIRST_YEAR - 1 || $fiscalYear > BsCalendar::LAST_YEAR - 1) {
            throw BsCalendar::yearError();
        }
        return new self($fiscalYear + 1, 3, BsCalendar::daysInMonth($fiscalYear + 1, 3));
    }

    // ---- month calendar ---------------------------------------------------------------------------

    /**
     * The weeks of a month (5 or 6), Sunday first; null before the 1st and after the last day.
     *
     * @return list<list<NepaliDate|null>>
     */
    public static function monthGrid(int $year, int $month): array
    {
        $first = new self($year, $month, 1);
        $length = $first->lengthOfMonth();
        $weeks = [];
        $week = \array_fill(0, $first->weekday(), null);
        for ($d = 1; $d <= $length; $d++) {
            $week[] = new self($year, $month, $d);
            if (\count($week) === 7) {
                $weeks[] = $week;
                $week = [];
            }
        }
        if (\count($week) > 0) {
            while (\count($week) < 7) {
                $week[] = null;
            }
            $weeks[] = $week;
        }
        return $weeks;
    }

    // ---- names and formatting ---------------------------------------------------------------------

    public function monthName(string $lang = 'en'): string
    {
        return BsCalendar::MONTH_NAMES[BsCalendar::lang($lang)][$this->month - 1];
    }

    public function weekdayName(string $lang = 'en'): string
    {
        return BsCalendar::WEEKDAY_NAMES[BsCalendar::lang($lang)][$this->weekday()];
    }

    /**
     * Tokens: yyyy yy MMMM MM M dd d EEEE EEE; 'quoted text' is copied ('' is one quote). Any other
     * ASCII letter throws. For 'ne' and 'hi' numbers are written in Devanagari digits.
     */
    public function format(string $pattern, string $lang = 'en'): string
    {
        $language = BsCalendar::lang($lang);
        $num = static fn (string $s): string => $language === 'en' ? $s : BsCalendar::toDevanagari($s);
        // Pattern letters and the quote are ASCII; every other byte (including UTF-8 text) is copied unchanged.
        $out = '';
        $n = \strlen($pattern);
        $i = 0;
        while ($i < $n) {
            $c = $pattern[$i];
            if ($c === "'") {
                $j = $i + 1;
                $literal = '';
                while (true) {
                    if ($j >= $n) {
                        throw new NepaliDateException('Unclosed quote in pattern');
                    }
                    if ($pattern[$j] === "'") {
                        if ($j + 1 < $n && $pattern[$j + 1] === "'") {
                            $literal .= "'";
                            $j += 2;
                            continue;
                        }
                        break;
                    }
                    $literal .= $pattern[$j];
                    $j++;
                }
                $out .= $j === $i + 1 ? "'" : $literal;
                $i = $j + 1;
                continue;
            }
            $code = \ord($c);
            if (($code >= 65 && $code <= 90) || ($code >= 97 && $code <= 122)) {
                $j = $i;
                while ($j < $n && $pattern[$j] === $c) {
                    $j++;
                }
                $run = $j - $i;
                if ($c === 'y' && $run === 4) {
                    $out .= $num(self::pad($this->year, 4));
                } elseif ($c === 'y' && $run === 2) {
                    $out .= $num(self::pad($this->year % 100, 2));
                } elseif ($c === 'M' && $run === 4) {
                    $out .= BsCalendar::MONTH_NAMES[$language][$this->month - 1];
                } elseif ($c === 'M' && $run === 2) {
                    $out .= $num(self::pad($this->month, 2));
                } elseif ($c === 'M' && $run === 1) {
                    $out .= $num((string) $this->month);
                } elseif ($c === 'd' && $run === 2) {
                    $out .= $num(self::pad($this->day, 2));
                } elseif ($c === 'd' && $run === 1) {
                    $out .= $num((string) $this->day);
                } elseif ($c === 'E' && $run === 4) {
                    $out .= BsCalendar::WEEKDAY_NAMES[$language][$this->weekday()];
                } elseif ($c === 'E' && $run === 3) {
                    $out .= BsCalendar::WEEKDAY_SHORT_NAMES[$language][$this->weekday()];
                } else {
                    throw new NepaliDateException('Unknown pattern letters "' . \substr($pattern, $i, $run) . '"');
                }
                $i = $j;
                continue;
            }
            $out .= $c;
            $i++;
        }
        return $out;
    }

    // ---- private helpers --------------------------------------------------------------------------

    private static function pad(int $n, int $width): string
    {
        return \str_pad((string) $n, $width, '0', \STR_PAD_LEFT);
    }

    private static function negate(int $n): int
    {
        if ($n === \PHP_INT_MIN) {
            throw BsCalendar::rangeError();
        }
        return -$n;
    }
}
