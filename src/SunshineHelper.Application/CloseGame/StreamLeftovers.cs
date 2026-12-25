using System.Globalization;
using SunshineHelper.Application.Channel;
using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Domain.Features;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.CloseGame;

/// <summary>A program opened in the stream that is still open. <paramref name="Window"/> is 0 when it has none to ask.</summary>
public sealed record StreamGroupMember(ProcessIdentity Process, nint Window, bool Elevated);

/// <summary>The programs Sunshine waits for before it ends the stream: everything that was born from the command it ran. Only a program
/// inside the group can list it, so the gate does (addendum 13 of docs/adr/0062-porteiro-da-transmissao-playnite-ja-aberto.md).</summary>
public interface IStreamGroup
{
    /// <summary>Asks the gate to say who is left and to stay until they are gone. False when no gate can.</summary>
    bool Ask();

    /// <summary>Who is left, without the gate; null while it has not answered.</summary>
    IReadOnlyList<StreamGroupMember>? Read();
}

/// <summary>How closing what kept the stream open went.</summary>
public enum StreamLeftoversResult
{
    /// <summary>Nobody is left, and the gate is gone: Sunshine ends the stream.</summary>
    Gone,

    /// <summary>Something stays open that only the person can decide about.</summary>
    NeedsPerson,

    /// <summary>Something stays open that the app could not close.</summary>
    Held,

    /// <summary>The gate did not say who is left (an older one): nothing was done.</summary>
    NoAnswer,
}

/// <summary>
/// Closes what keeps the stream open after Playnite closed (CE3, D-ENCERRAR-NAO-TERMINA): a store Playnite opened, for example. What to do
/// is <see cref="StreamLeftoverRule"/>; nothing that was open before the stream is ever in the list. Behind the switch
/// <c>closeGame.endLeftovers</c>.
/// </summary>
public sealed class StreamLeftovers(
    IStreamGroup group,
    IEndSessionPlaynite playnite,
    IGameWindowController windows,
    ICurrentSettingsProvider settings,
    TimeProvider time,
    Func<TimeSpan, CancellationToken, Task> delay,
    IDiagnosticLog log)
{
    private const string Area = "endSession";

    /// <summary>How long the gate has to answer.</summary>
    public static TimeSpan AnswerTimeout { get; } = TimeSpan.FromSeconds(3);

    /// <summary>How long what was ended has to be gone.</summary>
    public static TimeSpan EndTimeout { get; } = TimeSpan.FromSeconds(5);

    /// <summary>What Playnite itself leaves behind goes by then and is not worth a line.</summary>
    private static readonly TimeSpan _settles = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan _reading = TimeSpan.FromMilliseconds(250);

    public bool On => settings.Current.Features.IsEnabled(FeatureCatalog.EndLeftoversKey);

    public async Task<StreamLeftoversResult> CloseAsync(CancellationToken cancellationToken)
    {
        long started = time.GetTimestamp();
        HashSet<ProcessIdentity> asked = [];
        HashSet<ProcessIdentity> ended = [];
        bool named = false;
        if (playnite.GateRunning() && !group.Ask())
        {
            return StreamLeftoversResult.NoAnswer;
        }

        while (playnite.GateRunning())
        {
            TimeSpan elapsed = time.GetElapsedTime(started);
            IReadOnlyList<StreamGroupMember>? left = group.Read();
            if (left is null && elapsed >= AnswerTimeout)
            {
                return StreamLeftoversResult.NoAnswer;
            }

            if (left is { Count: > 0 })
            {
                IReadOnlyList<LeftoverAction> actions = StreamLeftoverRule.Decide([.. left.Select(Describe)], elapsed);
                if (!named && (elapsed >= _settles || actions.Contains(LeftoverAction.Ask)))
                {
                    named = true;
                    Name(left);
                }

                if (actions.Contains(LeftoverAction.AskPerson))
                {
                    return StreamLeftoversResult.NeedsPerson;
                }

                await ActAsync(left, actions, asked, ended, cancellationToken).ConfigureAwait(false);
            }

            // From here on, only what the app cannot touch is left, or what it ended does not go.
            bool leaving = ended.Count > 0 || left is { Count: 0 };
            if (elapsed >= StreamLeftoverRule.ClosesWithin + (leaving ? EndTimeout : TimeSpan.Zero))
            {
                return StreamLeftoversResult.Held;
            }

            await delay(_reading, cancellationToken).ConfigureAwait(false);
        }

        return StreamLeftoversResult.Gone;
    }

    private async Task ActAsync(
        IReadOnlyList<StreamGroupMember> left,
        IReadOnlyList<LeftoverAction> actions,
        HashSet<ProcessIdentity> asked,
        HashSet<ProcessIdentity> ended,
        CancellationToken cancellationToken)
    {
        for (int i = 0; i < left.Count; i++)
        {
            StreamGroupMember member = left[i];
            if (actions[i] == LeftoverAction.Ask && member.Window != 0 && asked.Add(member.Process))
            {
                windows.RequestCloseWindow(member.Process, member.Window);
            }
            else if (actions[i] == LeftoverAction.End && ended.Add(member.Process))
            {
                // Alone: what it started is in the group too and is judged by itself.
                bool gone = await windows.KillProcessAsync(member.Process, cancellationToken).ConfigureAwait(false);
                log.Write(
                    DiagnosticLevel.Warning,
                    Area,
                    DiagnosticEvents.StreamLeftoverEnded,
                    (gone ? "ended '" : "could not end '") + member.Process.Name + "': it did not close within 15 s");
            }
        }
    }

    private StreamLeftover Describe(StreamGroupMember member) => new(KindOf(member), windows.HasShownWindow(member.Process));

    private LeftoverKind KindOf(StreamGroupMember member)
    {
        if (member.Elevated)
        {
            return LeftoverKind.OutOfReach;
        }

        return CloseGameProtection.CheckName(member.Process.Name, settings.Current) switch
        {
            CloseGameProtectionReason.Fixed => LeftoverKind.OutOfReach,
            CloseGameProtectionReason.None => KnownLaunchers.Of(member.Process.Name) is null ? LeftoverKind.Other : LeftoverKind.Store,
            _ => LeftoverKind.Protected,
        };
    }

    private void Name(IReadOnlyList<StreamGroupMember> left)
    {
        IEnumerable<string> names = left
            .GroupBy(member => member.Process.Name, StringComparer.OrdinalIgnoreCase)
            .Select(same => "'" + same.Key + "'" + (same.Count() > 1 ? " x" + same.Count().ToString(CultureInfo.InvariantCulture) : string.Empty));
        log.Write(DiagnosticLevel.Info, Area, DiagnosticEvents.StreamHeld, "still open in the stream after Playnite closed: " + string.Join(", ", names));
    }
}
