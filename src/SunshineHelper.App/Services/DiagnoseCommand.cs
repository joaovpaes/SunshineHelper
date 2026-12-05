using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SunshineHelper.Application.Diagnostics;

namespace SunshineHelper.App.Services;

/// <summary>
/// <c>SunshineHelper.exe --diagnose [--horas N]</c> (ADR 0038, T9): writes a v2 diagnostic
/// package of the last N hours (without it, of the last session) to <c>%LOCALAPPDATA%\SunshineHelper\diagnosticos</c>, prints its
/// path on the standard output (seen when the caller redirects it, e.g. <c>| Out-String</c>)
/// and exits. Read-only: it opens no window, starts no pipe and changes nothing on the PC,
/// so it also works while the app is running.
/// </summary>
internal static class DiagnoseCommand
{
    public const int ExitOk = 0;
    public const int ExitBadArguments = 2;
    public const int ExitWriteFailed = 3;

    public static async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        var request = DiagnoseRequest.Parse(args, out string? error);
        if (request is null)
        {
            await Console.Error.WriteLineAsync(error).ConfigureAwait(false);
            return ExitBadArguments;
        }

        try
        {
            var package = await DiagnosticPackageCreator.CreateAsync(request.Hours, DiagnoseRequest.Flag, cancellationToken)
                .ConfigureAwait(false);
            await Console.Out.WriteLineAsync(package.Path).ConfigureAwait(false);
            return ExitOk;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await Console.Error.WriteLineAsync("could not write the package: " + ex.GetType().Name).ConfigureAwait(false);
            return ExitWriteFailed;
        }
    }
}
