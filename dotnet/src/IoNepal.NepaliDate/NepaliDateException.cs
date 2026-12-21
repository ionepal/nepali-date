// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;

namespace IoNepal.NepaliDate;

/// <summary>
/// Thrown when a Bikram Sambat date does not exist, a result falls outside BS 1000-01-01 … 5001-12-30,
/// an AD date does not exist, text cannot be parsed, or a format pattern or language is not recognised.
/// </summary>
public sealed class NepaliDateException : ArgumentOutOfRangeException
{
    /// <summary>Creates the exception with a message.</summary>
    public NepaliDateException(string message) : base(null, message) { }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    public NepaliDateException(string message, Exception innerException) : base(message, innerException) { }
}
