// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The light and dark colour presets (the same values as the web picker, web-picker/src/styles.mjs) and the
// size rules of the cells. Plain C#: colours are "#RRGGBB" text, turned into MAUI colours by the controls.
using System;

namespace IoNepal.NepaliDate.Maui
{
    internal sealed class ThemePalette
    {
        public string Primary = "", OnPrimary = "", Surface = "", Header = "", Text = "", Muted = "",
            Weekend = "", Disabled = "", Range = "", Border = "";

        public static readonly ThemePalette Light = new ThemePalette
        {
            Primary = "#003893", OnPrimary = "#FFFFFF", Surface = "#FFFFFF", Header = "#F3F5FA", Text = "#1C2230",
            Muted = "#7C8598", Weekend = "#C8102E", Disabled = "#C4C9D3", Range = "#DCE6FB", Border = "#DDE2EA",
        };

        public static readonly ThemePalette Dark = new ThemePalette
        {
            Primary = "#7EA6FF", OnPrimary = "#0B1220", Surface = "#1B1F27", Header = "#252B36", Text = "#E7EAF0",
            Muted = "#8D96A8", Weekend = "#FF7A8A", Disabled = "#4B5262", Range = "#2A3D66", Border = "#363D4A",
        };

        /// <summary>The preset for a theme; System follows the app's light/dark setting.</summary>
        public static ThemePalette For(NepaliPickerTheme theme, bool appIsDark) =>
            theme == NepaliPickerTheme.Dark || (theme == NepaliPickerTheme.System && appIsDark) ? Dark : Light;
    }

    /// <summary>Sizes derived from CellSize and FontSize.</summary>
    internal static class Metrics
    {
        public const double DefaultCellSize = 44;   // PICKER-SPEC §5: 44 × 44 pt touch targets on mobile
        public const double DefaultFontSize = 14;
        public const double DefaultCornerRadius = 12;
        public const double MinCellSize = 24;

        public static double Cell(double requested) =>
            double.IsNaN(requested) || double.IsInfinity(requested) || requested < MinCellSize ? MinCellSize : requested;

        public static double Font(double requested) =>
            double.IsNaN(requested) || double.IsInfinity(requested) || requested < 6 ? 6 : requested;

        public static double Radius(double requested) =>
            double.IsNaN(requested) || double.IsInfinity(requested) || requested < 0 ? 0 : requested;

        /// <summary>Diameter of the selection circle / today ring.</summary>
        public static double Circle(double cell) => Math.Max(8, cell - 4);

        /// <summary>Height of the weekday header row.</summary>
        public static double WeekdayRow(double cell) => Math.Round(cell * 0.75);

        /// <summary>Font size of the small AD number.</summary>
        public static double AdFont(double font) => Math.Max(7, Math.Round(font * 0.62, 1));

        /// <summary>Font size of a decoration label.</summary>
        public static double LabelFont(double font) => Math.Max(6, Math.Round(font * 0.55, 1));

        /// <summary>Width of the calendar grid (7 cells).</summary>
        public static double GridWidth(double cell) => 7 * cell;

        /// <summary>Height of the days area (weekday row + 6 weeks); the month and year lists use the same height.</summary>
        public static double DaysHeight(double cell) => WeekdayRow(cell) + 6 * cell;
    }
}
