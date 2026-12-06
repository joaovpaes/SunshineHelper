using SunshineHelper.Elevated.ElevatedClose;

// SunshineHelper.Elevated: the only program of this app that ever runs as administrator, and the
// only one Sunshine never runs (docs/adr/0061-auxiliar-elevado-separado-do-trigger.md). It is apart
// from SunshineHelper.Trigger so that an antivirus verdict on the optional "close games that run as
// administrator" feature cannot stop a stream from starting.

// "elevated-close": started elevated by a scheduled task to act on a game that runs as
// administrator (docs/adr/0017-fechar-jogo-de-administrador.md).
if (args.Length > 0 && string.Equals(args[0], ElevatedCloseRequest.Verb, StringComparison.Ordinal))
{
    return ElevatedCloseMode.Run(args);
}

// "install" and "uninstall": started by the app through UAC to copy this file to Program Files and
// register (or remove) that scheduled task (ADR 0017, section 5). The task cannot reach them: it
// always passes "elevated-close" first.
if (args.Length > 0 && ElevatedCloseSetupMode.IsSetupVerb(args[0]))
{
    return ElevatedCloseSetupMode.Run(args);
}

// Anything else is refused: nothing is done.
return (int)ElevatedCloseExitCode.BadArguments;
