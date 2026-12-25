using System.ComponentModel;
using System.Diagnostics;
using SunshineHelper.Application.CloseGame;
using SunshineHelper.Application.Launcher;
using SunshineHelper.Domain.Session;
using SunshineHelper.Infrastructure.CloseGame;

namespace SunshineHelper.Infrastructure.Launcher;

/// <summary>
/// The app's side of the list the gate writes (<see cref="WindowsStreamGroupReport"/>). The list is a file any program of the person can
/// write, so it only points: a program older than the gate was not born in the stream and is dropped, and so is everything when
/// Sunshine did not open the gate.
/// </summary>
public sealed class WindowsStreamGroup(string path) : IStreamGroup
{
    private static readonly TimeSpan _startTolerance = TimeSpan.FromSeconds(1);

    private DateTimeOffset _gateStart = DateTimeOffset.MaxValue;

    public bool Ask()
    {
        if (GateOpenedBySunshine() is not { } gate)
        {
            return false;
        }

        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        _gateStart = gate.StartedAt;
        return LaunchWaitRelease.SignalLeaveLast();
    }

    public IReadOnlyList<StreamGroupMember>? Read()
    {
        try
        {
            return Identify(StreamGroupFile.Parse(File.ReadAllText(path)), _gateStart);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not written yet, or being replaced: the next look reads it.
            return null;
        }
    }

    /// <summary>The programs behind <paramref name="ids"/> that started after <paramref name="gateStart"/> and still run.</summary>
    public static IReadOnlyList<StreamGroupMember> Identify(IReadOnlyList<int> ids, DateTimeOffset gateStart)
    {
        List<StreamGroupMember> members = [];
        foreach (int id in ids)
        {
            if (Identify(id) is { } member && member.Process.StartedAt >= gateStart - _startTolerance)
            {
                members.Add(member);
            }
        }

        return members;
    }

    private static StreamGroupMember? Identify(int id)
    {
        try
        {
            using Process process = Process.GetProcessById(id);
            if (WindowsProcessController.TryIdentify(process) is { } identity)
            {
                return new StreamGroupMember(identity, process.MainWindowHandle, Elevated: false);
            }

            // It cannot be opened: it runs as administrator.
            return SystemProcessList.Find(id) is { } listed ? new StreamGroupMember(listed.ToIdentity(), 0, Elevated: true) : null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // It is gone.
            return null;
        }
    }

    private static ProcessIdentity? GateOpenedBySunshine()
    {
        IReadOnlyDictionary<int, (int ParentId, string Name)> all = ProcessTree.ReadAll();
        return new WindowsProcessController().FindByNames([WindowsEndSessionPlaynite.GateProcessName])
            .FirstOrDefault(gate => all.TryGetValue(gate.Id, out (int ParentId, string Name) own)
                && all.TryGetValue(own.ParentId, out (int ParentId, string Name) parent)
                && string.Equals(parent.Name, "sunshine", StringComparison.OrdinalIgnoreCase));
    }
}
