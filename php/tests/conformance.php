<?php
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)
//
// Runs the shared conformance vectors (../../conformance/vectors.json) that every ionepal library must pass,
// plus a few hand-written checks. Plain PHP, no PHPUnit:  php tests/conformance.php   (exit code 1 on failure)

declare(strict_types=1);

use IoNepal\NepaliDate\BsCalendar;
use IoNepal\NepaliDate\NepaliDate;
use IoNepal\NepaliDate\NepaliDateException;
use IoNepal\NepaliDate\NepaliPeriod;

error_reporting(E_ALL);
ini_set('display_errors', '1');
set_error_handler(static function (int $severity, string $message, string $file, int $line): bool {
    throw new \ErrorException($message, 0, $severity, $file, $line);
});

spl_autoload_register(static function (string $class): void {
    $prefix = 'IoNepal\\NepaliDate\\';
    if (strncmp($class, $prefix, strlen($prefix)) === 0) {
        $file = __DIR__ . '/../src/' . str_replace('\\', '/', substr($class, strlen($prefix))) . '.php';
        if (is_file($file)) {
            require $file;
        }
    }
});

final class T
{
    public static int $pass = 0;
    public static int $fail = 0;
    /** @var list<string> */
    public static array $messages = [];

    public static function eq(mixed $actual, mixed $expected, string $label): void
    {
        if ($actual === $expected) {
            self::$pass++;
            return;
        }
        self::failed($label . ': expected ' . self::show($expected) . ', got ' . self::show($actual));
    }

    public static function ok(bool $condition, string $label): void
    {
        if ($condition) {
            self::$pass++;
        } else {
            self::failed($label);
        }
    }

    /** Passes if $f throws NepaliDateException. */
    public static function throws(callable $f, string $label): void
    {
        try {
            $f();
        } catch (NepaliDateException $e) {
            self::$pass++;
            return;
        } catch (\Throwable $e) {
            self::failed($label . ': expected NepaliDateException, got ' . get_class($e) . ': ' . $e->getMessage());
            return;
        }
        self::failed($label . ': expected NepaliDateException, nothing thrown');
    }

    /** Runs $f, turning any unexpected exception into a failure. */
    public static function guard(string $label, callable $f): void
    {
        try {
            $f();
        } catch (\Throwable $e) {
            self::failed($label . ': ' . get_class($e) . ': ' . $e->getMessage() . ' at ' . $e->getFile() . ':' . $e->getLine());
        }
    }

    private static function failed(string $message): void
    {
        self::$fail++;
        if (count(self::$messages) < 60) {
            self::$messages[] = $message;
        }
    }

    private static function show(mixed $value): string
    {
        if ($value instanceof \Stringable) {
            return get_class($value) . '(' . $value . ')';
        }
        return (string) json_encode($value, JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);
    }
}

$vectorsFile = __DIR__ . '/../../conformance/vectors.json';
$V = json_decode((string) file_get_contents($vectorsFile), true, 512, JSON_THROW_ON_ERROR);
$P = static fn (string $s): NepaliDate => NepaliDate::parse($s);
$iso = static fn (array $a): string => sprintf('%04d-%02d-%02d', $a[0], $a[1], $a[2]);
$label = static fn (array $v): string => json_encode($v, JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);

// ---- data and names ----
T::guard('data and names', static function () use ($V): void {
    T::eq(BsCalendar::DATA_VERSION, $V['version'], 'DATA_VERSION');
    T::eq([BsCalendar::FIRST_YEAR, BsCalendar::LAST_YEAR], [$V['firstYear'], $V['lastYear']], 'year bounds');
    T::eq(BsCalendar::CALENDAR_RULE, 'Surya-Dhruva 1.0', 'CALENDAR_RULE');
    if (array_key_exists('rule', $V)) {
        T::eq(BsCalendar::CALENDAR_RULE, $V['rule'], 'CALENDAR_RULE matches the vectors');
    }
    T::eq((string) NepaliDate::min(), $V['min'], 'MIN');
    T::eq((string) NepaliDate::max(), $V['max'], 'MAX');
    T::eq(BsCalendar::MONTH_NAMES, $V['names']['months'], 'MONTH_NAMES');
    T::eq(BsCalendar::WEEKDAY_NAMES, $V['names']['weekdays'], 'WEEKDAY_NAMES');
    T::eq(BsCalendar::WEEKDAY_SHORT_NAMES, $V['names']['weekdaysShort'], 'WEEKDAY_SHORT_NAMES');
    T::eq(NepaliDate::MONTH_NAMES, BsCalendar::MONTH_NAMES, 'NepaliDate::MONTH_NAMES');
});

// ---- every year start ----
T::guard('every year start', static function () use ($V): void {
    $starts = $V['yearStartJdn'];
    $last = count($starts) - 1;
    T::eq($last, BsCalendar::LAST_YEAR - BsCalendar::FIRST_YEAR + 1, 'yearStartJdn length');
    foreach ($starts as $i => $j) {
        if ($i < $last) {
            T::eq(NepaliDate::of($V['firstYear'] + $i, 1, 1)->toJdn(), $j, 'year start ' . ($V['firstYear'] + $i));
        } else {
            T::eq(NepaliDate::max()->toJdn() + 1, $j, 'end of the last year');
        }
    }
});

// ---- conversions ----
T::guard('conversions', static function () use ($V, $P, $iso, $label): void {
    foreach ($V['conversions'] as $v) {
        $l = $label($v);
        $d = $P($v['bs']);
        [$y, $m, $dd] = array_map('intval', explode('-', $v['ad']));
        T::eq($d->toJdn(), $v['jdn'], "toJdn $l");
        T::eq($iso($d->toAd()), $v['ad'], "toAd $l");
        T::eq((string) NepaliDate::fromAd($y, $m, $dd), $v['bs'], "fromAd $l");
        T::eq((string) NepaliDate::fromJdn($v['jdn']), $v['bs'], "fromJdn $l");
        T::eq(
            [$d->weekday(), $d->dayOfYear(), $d->lengthOfMonth(), $d->lengthOfYear()],
            [$v['weekday'], $v['dayOfYear'], $v['lengthOfMonth'], $v['lengthOfYear']],
            "reading $l"
        );
        // the native date type keeps the same day
        T::ok(NepaliDate::fromDateTime($d->toDateTimeImmutable())->equals($d), "DateTime round trip $l");
    }
    foreach ($V['invalidBs'] as [$y, $m, $d]) {
        T::eq(NepaliDate::isValid($y, $m, $d), false, "isValid BS $y-$m-$d");
        T::throws(static fn () => NepaliDate::of($y, $m, $d), "of BS $y-$m-$d");
    }
    foreach ($V['invalidAd'] as [$y, $m, $d]) {
        T::throws(static fn () => NepaliDate::fromAd($y, $m, $d), "fromAd AD $y-$m-$d");
    }
});

// ---- arithmetic ----
$runList = static function (string $name, callable $f) use ($V, $P, $label): void {
    foreach ($V[$name] as $v) {
        $l = $name . ' ' . $label($v);
        if (!empty($v['error'])) {
            T::throws(static fn () => $f($P($v['date']), $v['n']), $l);
        } else {
            T::eq((string) $f($P($v['date']), $v['n']), $v['result'], $l);
        }
    }
};
T::guard('arithmetic', static function () use ($runList): void {
    $runList('plusDays', static fn (NepaliDate $d, int $n) => $d->plusDays($n));
    $runList('plusMonths', static fn (NepaliDate $d, int $n) => $d->plusMonths($n));
    $runList('plusYears', static fn (NepaliDate $d, int $n) => $d->plusYears($n));
    $runList('withMonth', static fn (NepaliDate $d, int $n) => $d->withMonth($n));
    $runList('withYear', static fn (NepaliDate $d, int $n) => $d->withYear($n));
});

// ---- periods ----
T::guard('periods', static function () use ($V, $P, $label): void {
    foreach ($V['period'] as $v) {
        $a = $P($v['from']);
        $b = $P($v['to']);
        $p = $a->periodUntil($b);
        T::eq(
            [$p->years, $p->months, $p->days, $a->daysUntil($b), $a->monthsUntil($b), $a->yearsUntil($b)],
            [$v['years'], $v['months'], $v['days'], $v['daysUntil'], $v['monthsUntil'], $v['yearsUntil']],
            'period ' . $label($v)
        );
    }
});

// ---- fiscal year ----
T::guard('fiscal year', static function () use ($V, $P, $label): void {
    foreach ($V['fiscal'] as $v) {
        $l = 'fiscal ' . $label($v);
        if (array_key_exists('fiscalYearStart', $v)) {
            T::eq((string) NepaliDate::fiscalYearStart($v['fiscalYearStart']), $v['start'], $l);
            T::eq((string) NepaliDate::fiscalYearEnd($v['fiscalYearStart']), $v['end'], $l);
            continue;
        }
        $d = $P($v['date']);
        T::eq(
            [$d->fiscalYear(), $d->fiscalQuarter(), $d->fiscalYearLabel('en'), $d->fiscalYearLabel('ne')],
            [$v['fiscalYear'], $v['fiscalQuarter'], $v['labelEn'], $v['labelNe']],
            $l
        );
    }
});

// ---- format and parse ----
T::guard('format and parse', static function () use ($V, $P, $label): void {
    foreach ($V['format'] as $v) {
        $l = 'format ' . $label($v);
        if (!empty($v['error'])) {
            T::throws(static fn () => $P($v['date'])->format($v['pattern'], $v['lang']), $l);
        } else {
            T::eq($P($v['date'])->format($v['pattern'], $v['lang']), $v['result'], $l);
        }
    }
    foreach ($V['parse'] as $v) {
        $l = 'parse ' . $label($v);
        if (!empty($v['error'])) {
            T::throws(static fn () => NepaliDate::parse($v['text']), $l);
        } else {
            T::eq((string) NepaliDate::parse($v['text']), $v['result'], $l);
        }
    }
});

// ---- month grid ----
T::guard('month grid', static function () use ($V, $label): void {
    foreach ($V['monthGrid'] as $v) {
        $grid = NepaliDate::monthGrid($v['year'], $v['month']);
        $days = array_map(static fn (array $w): array => array_map(static fn (?NepaliDate $c): int => $c === null ? 0 : $c->day, $w), $grid);
        T::eq($days, $v['weeks'], 'monthGrid ' . $label($v));
    }
});

// ---- hand-written checks ----
T::guard('known day', static function (): void {
    $d = NepaliDate::of(2082, 1, 1);
    T::eq($d->toJdn(), 2460780, 'JDN of 2082-01-01');
    T::eq($d->toAd(), [2025, 4, 14], 'toAd');
    T::eq(BsCalendar::adToBs(2025, 4, 14), [2082, 1, 1], 'adToBs');
    T::eq(BsCalendar::bsToAd(2082, 1, 1), [2025, 4, 14], 'bsToAd');
    T::eq($d->weekday(), 1, 'weekday Monday = 1');
    T::eq($d->weekdayName('ne'), 'सोमबार', 'weekdayName ne');
    T::eq($d->monthName('hi'), 'वैशाख', 'monthName hi');
    T::eq($d->format('d MMMM yyyy, EEEE', 'ne'), '१ वैशाख २०८२, सोमबार', 'SPEC format example');
    T::eq($d->format("'तिथि' yyyy"), 'तिथि 2082', 'UTF-8 literal copied');
    T::eq($d->format('yyyy — dd'), '2082 — 01', 'UTF-8 outside quotes copied');
    T::eq($d->toDateTimeImmutable()->format('Y-m-d H:i:s e'), '2025-04-14 00:00:00 UTC', 'toDateTimeImmutable');
    T::ok(NepaliDate::fromDateTime(new \DateTimeImmutable('2025-04-14 23:59:59', new \DateTimeZone('Asia/Kathmandu')))->equals($d), 'fromDateTime keeps its own calendar date');
    T::eq(json_encode(['d' => $d]), '{"d":"2082-01-01"}', 'jsonSerialize');
    T::eq(json_encode($d->periodUntil(NepaliDate::of(2083, 2, 3))), '{"years":1,"months":1,"days":2}', 'period json');
    T::eq(NepaliDate::parse('२०८२/१/१')->equals($d), true, 'parse Devanagari');
    T::eq(BsCalendar::toDevanagari('2082/83'), '२०८२/८३', 'toDevanagari');
    T::eq(BsCalendar::toAsciiDigits('२०८२-०१-०१'), '2082-01-01', 'toAsciiDigits');
    T::eq(BsCalendar::floorDiv(-7, 2), -4, 'floorDiv');
    T::eq(BsCalendar::mod(-7, 3), 2, 'mod');
    T::eq(BsCalendar::mod(7, -3), -2, 'mod negative divisor');
});

T::guard('julian before 1582', static function (): void {
    T::ok(NepaliDate::fromAd(1582, 10, 4)->plusDays(1)->equals(NepaliDate::fromAd(1582, 10, 15)), 'Julian to Gregorian switch');
    // DateTime is proleptic Gregorian: its 1582-10-14 is the Julian 1582-10-04
    T::ok(NepaliDate::fromDateTime(new \DateTimeImmutable('1582-10-14', new \DateTimeZone('UTC')))->equals(NepaliDate::fromAd(1582, 10, 4)), 'proleptic DateTime');
    T::eq(NepaliDate::min()->toDateTimeImmutable()->format('Y-m-d'), '0943-03-28', 'MIN as proleptic Gregorian');
});

T::guard('today', static function (): void {
    $first = NepaliDate::of(2082, 1, 1);
    $utc = new \DateTimeZone('UTC');
    T::ok(NepaliDate::today(new \DateTimeImmutable('2025-04-13 18:15:00', $utc))->equals($first), 'today at 00:00 NST');
    T::ok(NepaliDate::today(new \DateTimeImmutable('2025-04-13 18:14:59', $utc))->equals($first->minusDays(1)), 'today one second before');
    T::ok(NepaliDate::today() instanceof NepaliDate, 'today()');
});

T::guard('value behaviour', static function (): void {
    $a = NepaliDate::of(2082, 1, 1);
    $b = NepaliDate::parse(' 2082.01.01 ');
    T::ok($a->equals($b) && $a == $b, 'equals');
    T::eq($a->compareTo($b), 0, 'compareTo 0');
    T::eq($a->compareTo($a->plusDays(1)), -1, 'compareTo -1');
    T::eq($a->plusDays(1)->compareTo($a), 1, 'compareTo 1');
    T::ok($a->isBefore($a->plusDays(1)) && $a->plusDays(1)->isAfter($a), 'isBefore/isAfter');
    T::eq($a->daysUntil($a->plusDays(40)), 40, 'daysUntil');
    T::eq($a->year . '/' . $a->month . '/' . $a->day, '2082/1/1', 'properties');
    T::eq((string) $a, '2082-01-01', '__toString');
    $d = NepaliDate::parse('2081-02-32'); // Jestha 2081 has 32 days, Asar 2081 has 31
    T::eq((string) $d->plusMonths(1), '2081-03-31', 'clamp to last day');
    T::eq((string) $d->withDay(1), '2081-02-01', 'withDay');
    T::eq((string) $d->firstDayOfMonth(), '2081-02-01', 'firstDayOfMonth');
    T::eq((string) $d->lastDayOfMonth(), '2081-02-32', 'lastDayOfMonth');
    T::eq((string) $d->firstDayOfYear(), '2081-01-01', 'firstDayOfYear');
    T::eq((string) $d->lastDayOfYear(), '2081-12-31', 'lastDayOfYear');
    T::ok($d->plusWeeks(3)->minusWeeks(3)->equals($d), 'weeks');
    T::ok($d->plusYears(3)->minusYears(3)->equals($d), 'years');
    T::ok($d->minusMonths(2)->plusMonths(2)->equals($d->minusMonths(2)->plusMonths(2)), 'months');
    $p = NepaliDate::of(2082, 1, 1)->periodUntil(NepaliDate::of(2081, 1, 1));
    T::eq([$p->years, $p->months, $p->days], [-1, 0, 0], 'negative period');
    T::eq(NepaliDate::isValid('2082', 1, 1), false, 'isValid with a string');
    T::eq(NepaliDate::isValid(2082.0, 1, 1), false, 'isValid with a float');
    try {
        /** @phpstan-ignore-next-line */
        $a->year = 2000;
        T::ok(false, 'readonly year');
    } catch (\Error $e) {
        T::ok(true, 'readonly year');
    }
    foreach ([
        'plusDays max' => static fn () => $a->plusDays(PHP_INT_MAX),
        'plusDays min' => static fn () => $a->plusDays(PHP_INT_MIN),
        'minusDays min' => static fn () => $a->minusDays(PHP_INT_MIN),
        'plusWeeks max' => static fn () => $a->plusWeeks(PHP_INT_MAX),
        'plusMonths max' => static fn () => $a->plusMonths(PHP_INT_MAX),
        'minusMonths min' => static fn () => $a->minusMonths(PHP_INT_MIN),
        'plusYears max' => static fn () => $a->plusYears(PHP_INT_MAX),
        'withDay 40' => static fn () => $a->withDay(40),
        'withMonth 13' => static fn () => $a->withMonth(13),
        'withYear 999' => static fn () => $a->withYear(999),
        'fromJdn 0' => static fn () => NepaliDate::fromJdn(0),
        'fromAd huge' => static fn () => NepaliDate::fromAd(PHP_INT_MAX, 1, 1),
        'fiscalYearEnd 5001' => static fn () => NepaliDate::fiscalYearEnd(5001),
        'fiscalYearEnd max' => static fn () => NepaliDate::fiscalYearEnd(PHP_INT_MAX),
        'fiscalYearStart 999' => static fn () => NepaliDate::fiscalYearStart(999),
        'monthGrid 13' => static fn () => NepaliDate::monthGrid(2082, 13),
        'format lang' => static fn () => $a->format('yyyy', 'fr'),
        'monthName lang' => static fn () => $a->monthName('xx'),
        'parse invalid UTF-8' => static fn () => NepaliDate::parse("2082-01-01\xff"),
        'daysInMonth year' => static fn () => BsCalendar::daysInMonth(5002, 1),
        'daysInYear year' => static fn () => BsCalendar::daysInYear(999),
        'fromDateTime outside' => static fn () => NepaliDate::fromDateTime(new \DateTimeImmutable('0900-01-01', new \DateTimeZone('UTC'))),
    ] as $name => $f) {
        T::throws($f, $name);
    }
    T::ok(is_subclass_of(NepaliDateException::class, \InvalidArgumentException::class), 'exception type');
    T::ok(new NepaliPeriod(1, 2, 3) instanceof \JsonSerializable, 'NepaliPeriod');
});

T::guard('month grids', static function (): void {
    foreach ([1000, 2082, 5001] as $y) {
        for ($m = 1; $m <= 12; $m++) {
            $grid = NepaliDate::monthGrid($y, $m);
            T::ok(count($grid) === 5 || count($grid) === 6, "grid weeks $y-$m");
            $days = [];
            foreach ($grid as $week) {
                T::eq(count($week), 7, "grid week length $y-$m");
                foreach ($week as $i => $c) {
                    if ($c !== null) {
                        $days[] = $c->day;
                        T::eq($c->weekday(), $i, "grid weekday $y-$m-{$c->day}");
                    }
                }
            }
            T::eq($days, range(1, BsCalendar::daysInMonth($y, $m)), "grid days $y-$m");
        }
    }
});

foreach (T::$messages as $message) {
    fwrite(STDERR, "FAIL $message\n");
}
echo 'ionepal Nepali Date (PHP ' . PHP_VERSION . '): ' . T::$pass . ' passed, ' . T::$fail . " failed\n";
exit(T::$fail > 0 ? 1 : 0);
