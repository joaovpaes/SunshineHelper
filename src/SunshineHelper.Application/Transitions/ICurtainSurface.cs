namespace SunshineHelper.Application.Transitions;

/// <summary>The curtain on screen, as <see cref="CurtainService"/> uses it.</summary>
public interface ICurtainSurface
{
    /// <summary>Draws <paramref name="view"/> and, when it is not up yet, fades it in.</summary>
    void Show(CurtainView view);

    /// <summary>Draws <paramref name="view"/> on the curtain that is up.</summary>
    void Update(CurtainView view);

    void Hide();

    /// <summary>The small label that says the curtain is pulled back (screen 39 of the prototype).</summary>
    void ShowRetracted();

    void HideRetracted();

    /// <summary>Tells the person the curtain gave up waiting.</summary>
    void NoticeTimeout();
}
