// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// MVVM example: the pickers' SelectedDate / RangeStart / RangeEnd are two-way bound to this view model, and
// SelectedDateChangedCommand reports every change.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Maui;

namespace MauiDemo;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private NepaliDate? _birthDate = NepaliDate.Of(2050, 5, 12);
    private NepaliDate? _from, _to;
    private string _log = "";

    public MainViewModel()
    {
        DateChangedCommand = new Command<NepaliDate?>(d => Log = "Command: " + (d?.ToString() ?? "cleared"));
        RangeCommand = new Command<NepaliRangeChangedEventArgs>(e => Log = "Range: " + e.Start + " … " + e.End);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public NepaliDate? BirthDate
    {
        get => _birthDate;
        set { if (Set(ref _birthDate, value)) OnPropertyChanged(nameof(BirthDateText)); }
    }

    /// <summary>The value shown in English and in Nepali, with its AD date.</summary>
    public string BirthDateText => _birthDate is NepaliDate d
        ? d.Format("d MMMM yyyy", "en") + " = " + d.Format("d MMMM yyyy", "ne") + " (AD " + d.ToDateTime().ToString("yyyy-MM-dd") + ")"
        : "No date";

    public NepaliDate? From
    {
        get => _from;
        set { if (Set(ref _from, value)) OnPropertyChanged(nameof(RangeText)); }
    }

    public NepaliDate? To
    {
        get => _to;
        set { if (Set(ref _to, value)) OnPropertyChanged(nameof(RangeText)); }
    }

    public string RangeText => _from != null && _to != null ? $"{_from} … {_to} ({_from.Value.DaysUntil(_to.Value) + 1} days)" : "No range";

    public string Log { get => _log; set => Set(ref _log, value); }

    public ICommand DateChangedCommand { get; }
    public ICommand RangeCommand { get; }

    /// <summary>The 15th of every month cannot be chosen in the "limited" picker.</summary>
    public Func<NepaliDate, bool> NoFifteenth { get; } = d => d.Day == 15;

    /// <summary>A holiday decoration example.</summary>
    public Func<NepaliDate, NepaliDayDecoration?> Holidays { get; } = d =>
        d.Month == 1 && d.Day == 1 ? new NepaliDayDecoration { Label = "नयाँ वर्ष", DotColor = Colors.Red, Tooltip = "New Year / नयाँ वर्ष" }
        : d.Day == 8 ? new NepaliDayDecoration { DotColor = Colors.Orange, Tooltip = "Event" }
        : null;

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
