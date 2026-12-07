using System.Windows.Forms;

namespace SunshineHelper.FakeGame;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var window = new Form { Text = "FakeGame", Width = 640, Height = 360, StartPosition = FormStartPosition.CenterScreen };
        Application.Run(window);
    }
}
