// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using Microsoft.Maui.Graphics;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>What a <c>DayDecorator</c> returns for a day: a small label, a dot, colours and a tooltip (holidays, events).</summary>
    public sealed class NepaliDayDecoration : IDayDecoration
    {
        /// <summary>Very short text under the day number.</summary>
        public string? Label { get; set; }
        /// <summary>Colour of a dot on the day; null = no dot.</summary>
        public Color? DotColor { get; set; }
        /// <summary>Colour of the day number; null = normal (ignored when the day is selected or disabled).</summary>
        public Color? TextColor { get; set; }
        /// <summary>Background circle of the day; null = none (ignored when the day is selected or disabled).</summary>
        public Color? BackgroundColor { get; set; }
        /// <summary>Description added to the day's accessible name (TalkBack, VoiceOver, Narrator).</summary>
        public string? Tooltip { get; set; }

        bool IDayDecoration.HasDot => DotColor != null;
    }
}
