using System.Globalization;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// What the <c>launcher</c> log line says about one game (E24c, docs/adr/0034-transicoes-sem-windows.md, addendum E24):
/// the store it came from and the launcher windows the curtain found in front. It is the data that checks the predictions
/// of docs/matriz-launchers.md. No game name, path or user name (P11).
/// </summary>
internal sealed class LauncherGameReport(string source, bool watched)
{
    private readonly List<CurtainLauncher> _inFront = [];
    private CurtainLauncher? _last;

    /// <summary>What the curtain saw in front at one reading; null when it was no launcher. One that stays, even while the
    /// curtain leaves and comes back, is one visit.</summary>
    public void Read(CurtainLauncher? launcher)
    {
        if (launcher is { } visit && visit != _last)
        {
            _inFront.Add(visit);
        }

        _last = launcher;
    }

    public string Line()
    {
        string front = !watched ? "not watched"
            : _inFront.Count == 0 ? "none"
            : string.Join(", ", _inFront
                .GroupBy(launcher => launcher)
                .Select(visits => string.Create(CultureInfo.InvariantCulture, $"{visits.Key} x{visits.Count()}")));
        return $"game from '{(source.Length == 0 ? "unknown" : source)}'; launcher window in front: {front}";
    }
}
