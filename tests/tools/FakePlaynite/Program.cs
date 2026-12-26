using System.Diagnostics;

namespace SunshineHelper.FakePlaynite;

// "Playnite.FullscreenApp.exe --shutdown" drops a flag next to the program and ends; any other start
// records itself in started.log and waits for the flag (for at most two minutes), then ends.
// restart.flag: the next start opens the program again and ends, as Playnite does after its automatic backup.
// open.flag: the running one opens the program whose path is written there, as Playnite opens a game.
// The flag is written by one process and deleted by another: while the other still has it open, the
// file call fails for a moment, so it is tried again instead of ending the program on an exception (E48b).
internal static class Program
{
    private static int Main(string[] args)
    {
        string folder = AppContext.BaseDirectory;
        string flag = Path.Combine(folder, "shutdown.flag");

        if (args.Contains("--shutdown", StringComparer.Ordinal))
        {
            Retry(() => File.WriteAllText(flag, "x"));
            return 0;
        }

        Retry(() => File.AppendAllText(Path.Combine(folder, "started.log"), DateTimeOffset.Now.ToString("O") + Environment.NewLine));
        string restart = Path.Combine(folder, "restart.flag");
        if (File.Exists(restart) && Retry(() => File.Delete(restart)))
        {
            Open(Environment.ProcessPath!, "--masterinstance");
            return 0;
        }

        string open = Path.Combine(folder, "open.flag");
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (DateTime.UtcNow < limit)
        {
            string program = string.Empty;
            if (File.Exists(open) && Retry(() => program = File.ReadAllText(open).Trim()) && Retry(() => File.Delete(open)))
            {
                Open(program);
            }

            if (File.Exists(flag) && Retry(() => File.Delete(flag)))
            {
                return 0;
            }

            Thread.Sleep(100);
        }

        return 0;
    }

    private static void Open(string program, string arguments = "")
    {
        using Process? opened = Process.Start(new ProcessStartInfo(program, arguments) { UseShellExecute = false });
    }

    // Up to about two seconds of tries; false if the file stayed busy all that time.
    private static bool Retry(Action action)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(50);
            }
        }

        return false;
    }
}
