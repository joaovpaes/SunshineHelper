using System.Globalization;

namespace SunshineHelper.Application.Diagnostics;

/// <summary>
/// The programs that passed in front during a short window: only the changes, each with its time.
/// For the log (D-MUSICA-TELA: which program takes the front after a screen change or after the
/// overlay closes). Program names only, never window titles.
/// </summary>
public sealed class FrontTrace
{
    /// <summary>The most changes written; a program flickering in front cannot grow the line.</summary>
    public const int MaxChanges = 12;

    private readonly List<string> _changes = [];
    private string? _last;
    private int _left;

    public void Add(TimeSpan at, string program)
    {
        if (program == _last)
        {
            return;
        }

        _last = program;
        if (_changes.Count == MaxChanges)
        {
            _left++;
            return;
        }

        _changes.Add(string.Create(CultureInfo.InvariantCulture, $"{(long)at.TotalMilliseconds} ms '{program}'"));
    }

    public string Describe()
    {
        if (_changes.Count == 0)
        {
            return "-";
        }

        string text = string.Join("; ", _changes);
        return _left == 0 ? text : string.Create(CultureInfo.InvariantCulture, $"{text}; +{_left} more");
    }
}
