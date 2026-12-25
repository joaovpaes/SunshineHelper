# What keeps the stream open after Playnite closed (CE3), in the tablet test (tablet_e2e.ps1): the block `encerrar` and the program of
# pretend it leaves behind. Only functions; the settings of the run, Check and Note come from tablet_e2e.ps1.

# ---- The program left behind -------------------------------------------------------------------------------------------

if (-not ('ShChild' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
// Starts a program as if another one had opened it: it is born in the same group (job) of Windows, which is what Sunshine waits for.
public static class ShChild {
    [StructLayout(LayoutKind.Sequential)] struct Startup {
        public int size; public IntPtr reserved, desktop, title; public int x, y, width, height, columns, rows, fill, flags;
        public short show, reservedSize; public IntPtr reservedData, input, output, error, attributes;
    }
    [StructLayout(LayoutKind.Sequential)] struct Born { public IntPtr process, thread; public int id, threadId; }
    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int id);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value, IntPtr size, IntPtr previous, IntPtr returned);
    [DllImport("kernel32.dll")] static extern void DeleteProcThreadAttributeList(IntPtr list);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool CreateProcessW(string program, StringBuilder line, IntPtr processAttributes, IntPtr threadAttributes, bool inherit, int flags, IntPtr environment, string folder, ref Startup startup, out Born born);
    public static int Start(int parentId, string line) {
        IntPtr parent = OpenProcess(0x0080, false, parentId);                       // PROCESS_CREATE_PROCESS
        if (parent == IntPtr.Zero) throw new Win32Exception();
        IntPtr size = IntPtr.Zero;
        InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size);
        IntPtr list = Marshal.AllocHGlobal(size), value = Marshal.AllocHGlobal(IntPtr.Size);
        try {
            Marshal.WriteIntPtr(value, parent);
            if (!InitializeProcThreadAttributeList(list, 1, 0, ref size)) throw new Win32Exception();
            if (!UpdateProcThreadAttribute(list, 0, (IntPtr)0x00020000, value, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero)) throw new Win32Exception();
            var startup = new Startup { size = Marshal.SizeOf(typeof(Startup)), attributes = list };
            Born born;
            if (!CreateProcessW(null, new StringBuilder(line), IntPtr.Zero, IntPtr.Zero, false, 0x00080000, IntPtr.Zero, null, ref startup, out born)) throw new Win32Exception();
            CloseHandle(born.thread); CloseHandle(born.process);
            DeleteProcThreadAttributeList(list);
            return born.id;
        } finally { Marshal.FreeHGlobal(list); Marshal.FreeHGlobal(value); CloseHandle(parent); }
    }
}
'@
}

# The program of pretend: with "window" it shows one, minimized, that refuses to close. It ends by itself after 4 min, so that nothing
# is left behind if the test is cut short.
function New-LeftoverProgram([string]$Path) {
    New-Item -ItemType Directory -Force (Split-Path $Path) | Out-Null
    Add-Type -OutputAssembly $Path -OutputType WindowsApplication -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System;
using System.Windows.Forms;
static class Left {
    [STAThread] static void Main(string[] args) {
        var end = new System.Threading.Timer(delegate { Environment.Exit(0); }, null, 240000, -1);
        if (args.Length == 0) System.Threading.Thread.Sleep(-1);
        var form = new Form { Text = "SunshineHelper: programa de teste", Width = 900, Height = 500, WindowState = FormWindowState.Minimized };
        form.FormClosing += delegate(object sender, FormClosingEventArgs e) { e.Cancel = true; };
        Application.Run(form);
        GC.KeepAlive(end);
    }
}
'@
}

# Opens it as Playnite would. "Battle.net" is a name the app knows as a store; nothing of the real one is touched.
function Start-Leftover([string]$Name, [switch]$Window) {
    $program = Join-Path $runDir "left\$Name.exe"
    if (-not (Test-Path -LiteralPath $program)) { New-LeftoverProgram $program }
    $playnite = Get-Process Playnite.FullscreenApp -ErrorAction Stop | Select-Object -First 1
    $line = "`"$program`"" + $(if ($Window) { ' window' })
    $script:leftover = Get-Process -Id ([ShChild]::Start($playnite.Id, $line))
    $null = $script:leftover.Handle   # held, the id cannot become another program's
    Start-Sleep 2
    Check 'the program of the test is open in the stream' (Test-LeftoverOpen)
}

# Never by its name: another program may have the same.
function Test-LeftoverOpen { [bool]($script:leftover -and -not $script:leftover.HasExited) }
function Stop-Leftover {
    if (Test-LeftoverOpen) { $script:leftover.Kill() }
    $script:leftover = $null
}

# ---- The block ----------------------------------------------------------------------------------------------------------

$leftoverAsked = 'curtain#\d+: a program keeps the stream open: asking whether to end it'

# "End session" is the last row of the overlay's first tab: more presses than rows do not go past it.
function Request-EndSession { Open-Overlay; Press down -Times 3; Press a; Start-Sleep 1; Press a }

# Playnite leaves as by its own menu, asked from the PC: that item sits next to "shut down the system", one press too many away.
function Close-PlayniteByItself {
    $playnite = Get-Process Playnite.FullscreenApp -ErrorAction Stop | Select-Object -First 1
    Start-Process $playnite.Path -ArgumentList '--shutdown'
}

function Get-SecondsBetween([string]$Log, [string]$First, [string]$Then) {
    $from = Get-LogTime $Log $First; $to = Get-LogTime $Log $Then
    if ($from -and $to) { [Math]::Round(($to - $from).TotalSeconds, 1) }
}

# The stream ended without anybody leaving on the tablet.
function Test-StreamEnds([int]$Mark, [string]$When) {
    Check "the stream ended by itself $When" (Wait-Until { -not (Get-Session) } 20)
    Check "Moonlight left the stream $When" (Wait-Until { -not (Test-StreamShown) } 15)
    Check "the curtain never said that it did not end $When" ((Get-LogSince $Mark) -notmatch 'curtain#\d+: shows the way out \(EndSession\)')
    Test-Restored $When
}

# One case: a stream of its own, the program left behind, and whatever happens to it. Nothing stays for the next one.
# $Steps, not $Body: inside Test-Case that name is its own, and the case would call itself for ever.
function Test-LeftoverCase([string]$Id, [string]$Title, [scriptblock]$Steps) {
    Test-Case $Id $Title {
        try { Start-Stream; & $Steps }
        finally {
            Stop-Leftover
            if (Get-Session) { Stop-Session 'after the case' }
        }
    }
}

function Invoke-LeftoversBlock {
    if (-not $settings.features.flags.'closeGame.endLeftovers') {
        Test-Case '20' 'o que segura a transmissão (CE3)' { Note 'closeGame.endLeftovers is off: turn it on in the General screen first' }
        return
    }
    Test-LeftoverCase '20' 'Encerrar sessão com um programa sem janela aberto' {
        Start-Leftover 'ShTestLeft'
        $mark = Get-LogMark
        Request-EndSession
        Check 'the app said who holds the stream' (Wait-Until { (Get-LogSince $mark) -match "still open in the stream after Playnite closed: [^\r\n]*'ShTestLeft'" } 30)
        $ended = Wait-Until { (Get-LogSince $mark) -match "ended 'ShTestLeft': it did not close within 15 s" } 25
        # The line of who holds it is written 1 s after the count begins.
        $wait = Get-SecondsBetween (Get-LogSince $mark) 'still open in the stream' "ended 'ShTestLeft'"
        Check 'it was ended after its 15 s' ($ended -and $wait -ge 13 -and $wait -le 17) "$wait s"
        Check 'nobody was asked' ((Get-LogSince $mark) -notmatch $leftoverAsked)
        Test-StreamEnds $mark 'after End session'
    }
    Test-LeftoverCase '20b' 'com janela: a cortina pergunta, e A encerra' {
        Start-Leftover 'ShTestLeft' -Window
        $mark = Get-LogMark
        Request-EndSession
        if (-not (Test-LeftoverQuestion $mark)) { return }
        Press a
        Check 'A ends it' (Wait-Until { (Get-LogSince $mark) -match "ended 'ShTestLeft': the person chose to end it" } 10)
        Test-StreamEnds $mark 'after A'
    }
    Test-LeftoverCase '20c' 'com janela: B mostra o programa, e a transmissão espera por ele' {
        Start-Leftover 'ShTestLeft' -Window
        $mark = Get-LogMark
        Request-EndSession
        if (-not (Test-LeftoverQuestion $mark)) { return }
        Press b
        Check 'B shows it' (Wait-Until { (Get-ForegroundName) -eq 'ShTestLeft' } 10) (Get-ForegroundName)
        Keep-Shot 'kept' -Asked
        Start-Sleep 10
        Check 'it was left open, and the stream with it' ((Test-LeftoverOpen) -and (Get-Session) -and (Test-StreamShown))
        Stop-Leftover   # as the person closing it
        Test-StreamEnds $mark 'once the program closed'
    }
    Test-LeftoverCase '20d' 'sair pelo Playnite com uma loja aberta: ela é encerrada sem pergunta' {
        Start-Leftover 'Battle.net' -Window
        $mark = Get-LogMark
        Close-PlayniteByItself
        Check 'the gate told the app' (Wait-Until { (Get-LogSince $mark) -match "still open in the stream after Playnite closed: [^\r\n]*'Battle\.net'" } 40)
        Check 'the store was ended' (Wait-Until { (Get-LogSince $mark) -match "ended 'Battle\.net': it did not close within 15 s" } 25)
        Check 'nobody was asked' ((Get-LogSince $mark) -notmatch $leftoverAsked)
        Test-StreamEnds $mark 'after leaving by Playnite'
        Check 'the log says that the person left' ((Get-LogSince $mark) -match 'the person left by Playnite; nobody holds the stream and the gate left')
    }
    Test-LeftoverCase '20e' 'sair pelo Playnite com um jogo aberto: nada é fechado' {
        Start-Leftover 'ShTestLeft'
        $mark = Get-LogMark
        Send-FalseStart   # Playnite says that a game runs
        Start-Sleep 3
        Close-PlayniteByItself
        Check 'the app closed nothing' (Wait-Until { (Get-LogSince $mark) -match 'the person left by Playnite, and nothing was closed: a game is open' } 40)
        Start-Sleep 20   # longer than the 15 s of the others
        Check 'the program is still open, and the stream with it' ((Test-LeftoverOpen) -and (Get-Session) -and (Test-StreamShown))
        Stop-Leftover
        Check 'the stream ended once it closed' (Wait-Until { -not (Get-Session) } 20)
        Test-Restored 'after the game'
    }
}

# The curtain asks 15 s after Playnite closed. Any press before it has been there for a second does not count.
function Test-LeftoverQuestion([int]$Mark) {
    $asked = Wait-Until { (Get-LogSince $Mark) -match $leftoverAsked } 50
    $wait = Get-SecondsBetween (Get-LogSince $Mark) 'still open in the stream' $leftoverAsked
    Check 'the curtain asks about it after 15 s' ($asked -and $wait -le 17) "$wait s"
    if ($asked) { Start-Sleep 2; Keep-Shot 'question' -Asked; Check 'nothing is ended while it asks' (Test-LeftoverOpen) }
    return $asked
}
