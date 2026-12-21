<?php
// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE)

declare(strict_types=1);

namespace IoNepal\NepaliDate;

/**
 * Thrown for a BS date that does not exist, a result outside BS 1000-01-01 ... 5001-12-30,
 * an AD date that does not exist, an unknown language, or a bad format pattern or text.
 */
class NepaliDateException extends \InvalidArgumentException
{
}
