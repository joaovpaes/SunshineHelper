using SunshineHelper.Domain.Transitions;

namespace SunshineHelper.Domain.Tests.Transitions;

/// <summary>What the tests of <see cref="SunshineHelper.Domain.Transitions.CurtainRule"/> start from.</summary>
public abstract class CurtainRuleTest
{
    protected static readonly DateTimeOffset _t0 = new(2026, 12, 11, 20, 0, 0, TimeSpan.Zero);
    protected static readonly CurtainTimings _timings = CurtainTimings.Default;

    protected static CurtainState Open(CurtainKind kind) => CurtainRule.Open(CurtainState.Hidden, kind, _t0, _timings).State;
}
