using SunshineHelper.Application.Diagnostics;
using SunshineHelper.Application.Session;
using SunshineHelper.Domain.Session;
using SunshineHelper.Domain.Settings;
using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Application.Transitions;

/// <summary>
/// What the curtain draws (ROADMAP REF10): the card of the device or the picture of the game, and the lines that say how far it
/// is. Decides nothing about when it shows.
/// </summary>
internal sealed class CurtainPicture
{
    private readonly ICurtainCovers _covers;
    private readonly LiveSessionOwner _live;
    private readonly IDiagnosticLog _log;
    private DesiredEnvironment _desired = new();
    private CurtainCard? _card;
    private CurtainCover _cover = CurtainCover.Generated;
    private string? _coverGame;

    public CurtainPicture(ICurtainCovers covers, LiveSessionOwner live, IDiagnosticLog log)
    {
        _covers = covers;
        _live = live;
        _log = log;
    }

    /// <summary>A stream is starting: the card of its profile and what the profile will change.</summary>
    public void StreamStarting(ProfileCurtainSettings curtain, DesiredEnvironment desired)
    {
        _desired = desired;
        _card = new(
            curtain.IconId,
            curtain.ColorId,
            _live.Current.CurtainOn() && curtain is { Kind: CurtainCardKind.Image, ImageFile: { } file } ? _covers.CardImage(file) : null);
    }

    /// <summary>One picture per transition: a curtain that is up never swaps the card of the game it shows.</summary>
    public void ChooseCover(CurtainState state, int processId)
    {
        LiveSession session = _live.Current;
        LiveGameFacts known = session.Game;
        bool upForAGame = state.Phase != CurtainPhase.Hidden && state.Kind != CurtainKind.Connect;
        if (!session.CurtainOn() || (upForAGame && string.Equals(_coverGame, known.Name, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        _coverGame = known.Name;
        _cover = CurtainCover.Generated;
        if (known.Name is not { } game)
        {
            return;
        }

        string path = known.Cover is { } sent && string.Equals(sent.Game, game, StringComparison.OrdinalIgnoreCase) ? sent.Path : string.Empty;
        _cover = _covers.Pick(game, path, processId);
        string source = _cover.Source switch { CurtainCoverSource.Playnite => "playnite", CurtainCoverSource.Icon => "icone", _ => "gerada" };
        _log.Write(DiagnosticLevel.Info, CurtainService.Area, DiagnosticEvents.CurtainCover, "capa: " + source);
    }

    /// <summary>The game that was starting is in front, the only moment its icon can be read; a game with a cover never needs
    /// it.</summary>
    public void KeepIcon(ProcessIdentity? running)
    {
        if (_cover.Source == CurtainCoverSource.Generated && _live.Current.Game.Name is { } game && running is { } process)
        {
            _covers.KeepIcon(game, process.Id);
        }
    }

    /// <param name="kind">Which curtain is up.</param>
    /// <param name="askingAbout">The store it asks about; null when it asks about none.</param>
    /// <param name="askingAboutGame">What it asks about the game that does not leave; null when it asks nothing.</param>
    /// <param name="exit">Where its way out leads; null while it shows none.</param>
    public CurtainView View(CurtainKind kind, CurtainLauncher? askingAbout, GameQuestion? askingAboutGame, CurtainExit? exit)
    {
        // The session comes and goes with the device's card; everything between them is about a game.
        bool device = kind == CurtainKind.Connect || CurtainRule.EndsSession(kind);
        LiveSession known = _live.Current;
        return new(
            kind,
            known.Stream?.Device ?? string.Empty,
            known.Stream?.Profile,
            known.Game.Name,
            known.Game.Source,
            Steps(kind, known),
            askingAbout,
            device ? null : _cover,
            device ? _card : null,
            askingAboutGame,
            exit,
            known.Ending?.HeldBy);
    }

    private List<CurtainStepView> Steps(CurtainKind kind, LiveSession known)
    {
        CurtainStepView Step(CurtainStepText text, CurtainStepState state, string? argument = null) => new(text, state, argument);

        switch (kind)
        {
            case CurtainKind.Connect:
                return CurtainConnectSteps.For(_desired, known.ProfileApplied());
            case CurtainKind.Launch:
                return
                [
                    Step(CurtainStepText.PlayniteBehind, CurtainStepState.Done),
                    Step(CurtainStepText.WaitingGameWindow, CurtainStepState.Running),
                    Step(CurtainStepText.GameInFront, CurtainStepState.Pending),
                ];
            case CurtainKind.Close:
                return
                [
                    Step(CurtainStepText.CloseRequested, CurtainStepState.Done),
                    Step(CurtainStepText.GameClosed, CurtainStepState.Running),
                    Step(CurtainStepText.PlayniteInFront, CurtainStepState.Pending),
                ];
            case CurtainKind.GameEnded:
                return
                [
                    Step(CurtainStepText.GameClosed, CurtainStepState.Done),
                    Step(CurtainStepText.PlayniteInFront, CurtainStepState.Running),
                ];
            case CurtainKind.PlayniteLeft:
                return EndSessionSteps(new LiveEnding(EndSessionStage.ClosingPlaynite, WithGame: false));
            case CurtainKind.EndSession:
                return EndSessionSteps(known.Ending ?? new LiveEnding(EndSessionStage.EndingStream, WithGame: false));
            default:
                return [Step(CurtainStepText.PlayniteInFront, CurtainStepState.Running)];
        }
    }

    private static List<CurtainStepView> EndSessionSteps(LiveEnding ending)
    {
        EndSessionStage stage = ending.Stage;
        List<CurtainStepView> steps = [];
        if (ending.WithGame)
        {
            steps.Add(stage == EndSessionStage.ClosingGame
                ? new(CurtainStepText.ClosingGame, CurtainStepState.Running)
                : new(CurtainStepText.GameClosed, CurtainStepState.Done));
        }

        steps.Add(stage switch
        {
            EndSessionStage.ClosingGame => new(CurtainStepText.ClosingPlaynite, CurtainStepState.Pending),
            EndSessionStage.ClosingPlaynite => new(CurtainStepText.ClosingPlaynite, CurtainStepState.Running),
            _ => new(CurtainStepText.PlayniteClosed, CurtainStepState.Done),
        });

        // One that did not close has no line in the last stage: the bar at the bottom says it.
        if (stage == EndSessionStage.ClosingLeftovers)
        {
            steps.Add(new(CurtainStepText.ClosingLeftover, CurtainStepState.Running));
        }
        else if (ending is { WithLeftovers: true, HeldBy: null })
        {
            steps.Add(new(CurtainStepText.LeftoversClosed, CurtainStepState.Done));
        }

        steps.Add(new(CurtainStepText.EndingStream, stage == EndSessionStage.EndingStream ? CurtainStepState.Running : CurtainStepState.Pending));
        return steps;
    }
}
