using System.ComponentModel;

namespace Codenames.ViewModels;

public sealed class CardViewModel : INotifyPropertyChanged
{
    private string _word = string.Empty;
    private string _secret = string.Empty;
    private string? _revealed;

    public int Index { get; init; }

    public string Word
    {
        get => _word;
        set
        {
            if (_word == value) return;
            _word = value;
            OnPropertyChanged(nameof(Word));
        }
    }

    public string Secret
    {
        get => _secret;
        set
        {
            if (_secret == value) return;
            _secret = value;
            Refresh();
        }
    }

    public string? Revealed
    {
        get => _revealed;
        set
        {
            if (_revealed == value) return;
            _revealed = value;
            Refresh();
        }
    }

    public Color Background => Revealed is not null
        ? Solid(Revealed)
        : Secret.Length > 0 ? Faded(Secret) : Color.FromArgb("#EDE7DA");

    public Color Foreground => Revealed is null
        ? Color.FromArgb("#1F2430")
        : Colors.White;

    public string Hint => Revealed is not null
        ? Title(Revealed)
        : Secret.Length > 0 ? Title(Secret) : string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Refresh()
    {
        OnPropertyChanged(nameof(Background));
        OnPropertyChanged(nameof(Foreground));
        OnPropertyChanged(nameof(Hint));
        OnPropertyChanged(nameof(Revealed));
    }

    private void OnPropertyChanged(string name)
    {
        try
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        catch
        {
        }
    }

    public static string Title(string kind) => kind switch
    {
        "Red" => "КРАСНЫЙ АГЕНТ",
        "Blue" => "СИНИЙ АГЕНТ",
        "Neutral" => "МИРНЫЙ ЖИТЕЛЬ",
        "Assassin" => "УБИЙЦА",
        _ => string.Empty
    };

    private static Color Solid(string kind) => kind switch
    {
        "Red" => Color.FromArgb("#C0392B"),
        "Blue" => Color.FromArgb("#2471A3"),
        "Neutral" => Color.FromArgb("#8D8478"),
        "Assassin" => Color.FromArgb("#17202A"),
        _ => Color.FromArgb("#EDE7DA")
    };

    private static Color Faded(string kind) => kind switch
    {
        "Red" => Color.FromArgb("#F7C6C0"),
        "Blue" => Color.FromArgb("#C3DDF2"),
        "Neutral" => Color.FromArgb("#E4E0D6"),
        "Assassin" => Color.FromArgb("#AEB6BF"),
        _ => Color.FromArgb("#EDE7DA")
    };
}