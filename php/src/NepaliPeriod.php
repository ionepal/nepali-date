<?php
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)

declare(strict_types=1);

namespace IoNepal\NepaliDate;

/**
 * Years, months and days between two dates, counted like an age (all three negative if backwards).
 */
final class NepaliPeriod implements \JsonSerializable
{
    public function __construct(
        public readonly int $years,
        public readonly int $months,
        public readonly int $days,
    ) {
    }

    /** @return array{years: int, months: int, days: int} */
    public function toArray(): array
    {
        return ['years' => $this->years, 'months' => $this->months, 'days' => $this->days];
    }

    /** @return array{years: int, months: int, days: int} */
    public function jsonSerialize(): array
    {
        return $this->toArray();
    }
}
