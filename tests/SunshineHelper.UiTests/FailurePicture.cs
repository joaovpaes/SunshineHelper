using System.Reflection;
using FlaUI.Core.Capturing;
using Xunit;

namespace SunshineHelper.UiTests;

/// <summary>
/// Base of the screen tests: when a test fails, the screen as it was goes to <c>TestResults/ui-falhas</c>, which the
/// CI uploads with the other evidence (CI2, ADR 0036). Nothing is written for a test that passes or skips.
/// </summary>
public abstract class PicturedTest : IAsyncDisposable
{
    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        if (AppFixture.Enabled && TestContext.Current.TestState?.Result == TestResult.Failed)
        {
            FailurePicture.Take(TestContext.Current.TestMethod?.MethodName ?? "teste");
        }

        return ValueTask.CompletedTask;
    }
}

internal static class FailurePicture
{
    private static readonly string _folder = typeof(FailurePicture).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .First(a => a.Key == "FailurePictures").Value!;

    /// <summary>Saves the whole screen, so a message box or another window over the app shows too.</summary>
    public static void Take(string name)
    {
        try
        {
            Directory.CreateDirectory(_folder);
            using var picture = Capture.Screen();
            picture.ToFile(Path.Combine(_folder, name + ".png"));
        }
        catch (Exception ex)
        {
            // The picture is extra: the test must fail for its own reason, not for this one.
            Console.WriteLine("No picture of the failure: " + ex.Message);
        }
    }
}
