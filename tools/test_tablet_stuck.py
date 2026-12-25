# -*- coding: utf-8 -*-
"""Os blocos `preso` (CE1) e `antes` (CE4) do teste no tablet com um app de mentira: o que aceitam, o que reprovam e em quem nunca mexem."""
import concurrent.futures, unittest

from tablet_ps import SHELL, rodar

PRESO, ANTES = "Invoke-StuckBlock", "Invoke-OldProgramBlock"


def bloco(chamada, app="", ligado="$true"):
    return rodar(FALSO.replace("LIGADO", ligado).replace("# APP", app) + "\n" + chamada).splitlines()


def do_caso(linhas, caso):
    return "\n" + "\n".join(linhas).split(f"CASE {caso}\n")[1].split("CASE ")[0]


@unittest.skipUnless(SHELL, "sem PowerShell")
class JogoPresoEProgramaAntigo(unittest.TestCase):
    def test_o_app_que_faz_tudo_certo_passa_e_nada_fica_aberto(self):
        for chamada, casos in ((PRESO, ["CASE 23", "CASE 23b", "CASE 23c", "CASE 23d"]), (ANTES, ["CASE 24"])):
            with self.subTest(chamada):
                linhas = bloco(chamada)
                self.assertEqual([l for l in linhas if l.startswith("FAIL")], [], linhas)
                self.assertEqual([l for l in linhas if l.startswith("CASE")], casos)
                self.assertEqual([l for l in linhas if l.startswith("LEFT")], ["LEFT nothing"] * len(casos))

    def test_com_o_interruptor_desligado_nada_comeca(self):
        self.assertEqual([l.split(":")[0] for l in bloco(PRESO, ligado="$false")], ["CASE 23", "NOTE closeGame.endStuck is off in settings.json", "LEFT nothing"])
        self.assertEqual([l.split(":")[0] for l in bloco(ANTES, ligado="$false")], ["CASE 24", "NOTE overlay.endOpenedBefore is off in settings.json", "LEFT nothing"])

    def test_nos_programas_da_pessoa_a_resposta_e_sempre_b(self):
        linhas = bloco(ANTES)
        self.assertIn("ASKED x editor", linhas, "o programa da pessoa vem antes na lista")
        self.assertEqual([l for l in linhas if l.startswith("TOUCHED")], [])
        # O programa do teste some da lista: o bloco reprova sem confirmar nada.
        linhas = bloco(ANTES, app="$listed = $false")
        self.assertIn("FAIL X asks about the program", linhas)
        self.assertEqual([l for l in linhas if l.startswith("TOUCHED")], [])
        self.assertIn("LEFT nothing", linhas)

    def test_cada_defeito_reprova_o_caso_dele_e_nada_fica_aberto(self):
        defeitos = (
            # O defeito de 2026-12-23: o jogo sem janela ficava preso, e a transmissão com ele.
            (PRESO, "$ends = $false", "23b", "it waited its 45 s"),
            (PRESO, "$ends = $false", "23c", "the stuck game was ended"),
            (PRESO, "$endAt = 20", "23b", "it waited its 45 s"),
            (PRESO, "$asksStuck = $true", "23b", "nobody was asked"),
            (PRESO, "$askAt = 60", "23", "the curtain asks about the game after 15 s"),
            (PRESO, "$askAt = 3", "23", "the curtain asks about the game after 15 s"),
            (PRESO, "$impatient = $true", "23", "nothing is ended while it asks"),
            (PRESO, "$comesBack = $true", "23", "and nobody ends it later"),
            (PRESO, "$ignoresA = $true", "23", "the app ended the game"),
            (PRESO, "$streamStays = $true", "23c", "the stream ended by itself"),
            (PRESO, "$endsUnasked = $true", "23d", "the curtain asks about the game after 45 s"),
            (ANTES, "$warns = $false", "24", "Y says that it was open before the stream"),
            (ANTES, "$endsOnB = $true", "24", "B ends nothing"),
            (ANTES, "$endsChild = $true", "24", "what it had started goes on"),
            (ANTES, "$endsGame = $true", "24", "the game goes on, in front"),
        )
        rodadas = list(dict.fromkeys((chamada, defeito) for chamada, defeito, _, _ in defeitos))
        with concurrent.futures.ThreadPoolExecutor(4) as juntos:
            saidas = dict(zip(rodadas, juntos.map(lambda r: bloco(r[0], app=r[1]), rodadas)))
        for chamada, defeito, caso, texto in defeitos:
            with self.subTest(defeito, caso=caso, texto=texto):
                linhas = saidas[chamada, defeito]
                self.assertIn(f"\nFAIL {texto}", do_caso(linhas, caso))
                self.assertEqual({l for l in linhas if l.startswith("LEFT")}, {"LEFT nothing"})


# As funções de verdade dos blocos; o relógio, o controle, a janela do overlay e o app são falsos. O app escreve no log o que o de verdade
# escreveria.
FALSO = r"""
Get-ToolFunction 'Test-FeatureOn', 'Get-LogTime', 'Test-LeftoverOpen', 'Stop-Leftover', 'Request-EndSession', 'Get-SecondsBetween', 'Stop-PretendGame', 'Request-CloseGame',
    'Test-GameEnded', 'Test-PlayniteIsBack', 'Test-GameQuestion', 'Test-StuckCase', 'Invoke-StuckBlock', 'Find-OldProgram', 'Test-OldRunning',
    'Invoke-OldProgramBlock' | ForEach-Object { . ([scriptblock]::Create($_)) }
$tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsFolder 'tablet_stuck.ps1'), [ref]$null, [ref]$null)
$tree.FindAll({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -in '$askedToClose', '$gameAsked', '$pretendName' }, $true) |
    ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
$settings = [pscustomobject]@{ features = [pscustomobject]@{ flags = [pscustomobject]@{ 'closeGame.endStuck' = LIGADO; 'overlay.endOpenedBefore' = LIGADO } } }
$ends = $true; $endAt = 45; $asksStuck = $false; $askAt = 15; $impatient = $false; $comesBack = $false; $ignoresA = $false; $streamStays = $false
$endsUnasked = $false; $warns = $true; $endsOnB = $false; $endsChild = $false; $endsGame = $false; $listed = $true
# APP
$runDir = [IO.Path]::GetTempPath()
$recordPath = Join-Path $runDir "sh-record-$PID.json"
$script:now = [datetime]'2026-12-25T20:00:00'; $script:log = "before`n"; $script:events = @()
function Say([string]$Area, [string]$Text) { $script:log += "$($script:now.ToString('yyyy-MM-dd HH:mm:ss.fff')) [INFO] ${Area}: $Text`n" }
function At([double]$Seconds, [scriptblock]$Do) { $script:events += [pscustomobject]@{ Time = $script:now.AddSeconds($Seconds); Do = $Do } }
function Start-Sleep([double]$Seconds, [int]$Milliseconds) {
    $end = $script:now.AddSeconds($Seconds + $Milliseconds / 1000)
    while ($next = $script:events | Where-Object Time -le $end | Sort-Object Time | Select-Object -First 1) {
        $script:events = @($script:events | Where-Object { $_ -ne $next }); $script:now = $next.Time; & $next.Do
    }
    $script:now = $end
}
function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $end = $script:now.AddSeconds($TimeoutSeconds)
    while (-not (& $Condition)) { if ($script:now -ge $end) { return $false }; Start-Sleep 0.5 }
    return $true
}
function New-Pretend([string]$Mode) {
    $made = [pscustomobject]@{ Mode = $Mode; HasExited = $false; Handle = 1; Id = 7 }
    $made | Add-Member ScriptMethod Kill { $this.HasExited = $true }
    # The person leaves by the game's own menu.
    $made | Add-Member ScriptMethod CloseMainWindow {
        Say 'curtain#6301' 'shown (GameEnded)'
        if ($endsUnasked) { At 45 { End-Game ': it was asked to close; it stayed 45 s without a window' } }
        else { At 45 { Ask-Game 'stuck without a window' ': the person left it by its own menu and chose to end it; it stayed 45 s without a window' } }
    }
    $made
}
function Get-RecordPath { $recordPath }
function Read-Shared([string]$Path) { Get-Content -LiteralPath $Path -Raw }
function Send-GameNotice { }
function New-PretendProgram { }
function Start-PretendGame([string]$Mode) {
    if (-not $script:stream) { throw 'no stream' }
    $script:leftover = New-Pretend $Mode
    Set-Content -LiteralPath $recordPath -Value (ConvertTo-Json @{ name = $pretendName })
    $script:front = 'ShTestGame'
}
function End-Game([string]$Because) {
    $script:leftover.HasExited = $true; $script:front = 'Playnite.FullscreenApp'
    Say 'closeGame#4005' "ended 'ShTestGame'$Because"
    if ($script:ending -and -not $streamStays) { At 5 { $script:stream = $false } }
}
function Ask-Game([string]$What, [string]$Because) {
    $script:question = $Because; $script:questionOpen = $true
    Say 'curtain#6313' "the game is ${What}: asking whether to end it"
    if ($impatient) { End-Game '' }
}
function Close-Game {
    Say 'closeGame#4001' "overlay: will ask 'ShTestGame' to close (source extension)"
    if ($script:leftover.Mode -eq 'keep') { At $askAt { Ask-Game 'still open' '' }; return }
    if ($asksStuck) { At 40 { Ask-Game 'still open' '' } }
    if ($ends) { At $endAt { if (Test-LeftoverOpen) { End-Game ': it was asked to close; it stayed 45 s without a window' } } }
}
$editor = [pscustomobject]@{ Name = 'editor' }
function Press([string]$Buttons, [int]$Times = 1) {
    if ($script:questionOpen) {
        $script:questionOpen = $false
        if ($Buttons -eq 'a') { Say 'curtain#6313' 'the person ends the game (A)'; if (-not $ignoresA) { End-Game $script:question } }
        else { Say 'curtain#6313' 'the person leaves the game open (B)'; $script:front = 'ShTestGame'; if ($comesBack) { At 30 { End-Game '' } } }
        return
    }
    if ($script:list) { Press-List $Buttons; return }
    $script:presses += @($Buttons) * $Times
    switch ($script:presses -join ' ') {
        'overlay down a a' { Close-Game }
        'overlay down down down a a' { $script:ending = $true; Close-Game }
    }
}
# The Windows tab: a program of the person, the launcher (which may not be closed) and the one of the test.
function Press-List([string]$Button) {
    if ($script:about) {
        $name, $action = $script:about; $script:about = $null
        if ($Button -eq 'a' -and $name -ne 'ShTestOld') { Write-Host "TOUCHED $name" }
        elseif ($Button -eq 'a' -and $action -eq 'x') { Say 'windows#8101' "asked 'ShTestOld' to close its window" }
        elseif ($Button -eq 'a' -or ($action -eq 'y' -and $endsOnB -and $name -eq 'ShTestOld')) {
            $script:old.HasExited = $true
            if ($endsChild) { $script:oldChild.HasExited = $true }
            if ($endsGame) { $script:leftover.HasExited = $true }
            Say 'windows#8108' "ended 'ShTestOld', which was open before the stream; what it had started was left alone"
        }
        return
    }
    switch ($Button) {
        'down' { $script:row = [Math]::Min($script:row + 1, $script:list.Count - 1) }
        'b' { $script:list = $null }   # out of the tab
        { $_ -in 'x', 'y' } {
            $name = $script:list[$script:row]
            if ($name -ne 'launcher') { $script:about = $name, $Button; Write-Host "ASKED $Button $name" }
        }
    }
}
function Get-ProgramQuestion {
    if (-not $script:about) { return }
    $name, $action = $script:about
    "$(if ($action -eq 'x') { 'Fechar' } else { 'Finalizar' }) '$name'?`n$(if ($action -eq 'y' -and $warns) { 'Ele já estava aberto antes da transmissão.' } else { 'Encerra.' })"
}
function Open-Overlay { $script:presses = @('overlay') }
function Open-Tab([int]$Index) { if ($Index -ne 3) { throw "tab $Index" }; $script:row = 0; $script:list = @('editor', 'launcher') + $(if ($listed) { 'ShTestOld' }) }
function Close-Tab { $script:list = $null }
function Start-Process { $script:oldChild = New-Pretend 'child'; New-Pretend 'old' }
function Get-CimInstance { [pscustomobject]@{ ProcessId = 7 } }
function Get-Process { $script:oldChild }
function Start-Stream { $script:stream = $true; $script:front = 'Playnite.FullscreenApp' }
function Stop-Session { $script:stream = $false }
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-ForegroundName { $script:front }
function Get-Session { if ($script:stream) { 'session' } }
function Test-StreamShown { $script:stream }
function Test-Frozen { $false }
function Test-PlayniteResponds { }
function Test-Restored([string]$When) { Check "PC back as before $When" (-not $script:stream) }
function Keep-Shot { }
function Note([string]$Text) { Write-Host "NOTE $Text" }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { Write-Host "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail".Trim() }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    Write-Host "CASE $Id"
    $script:events = @(); $script:leftover = $null; $script:question = $null; $script:questionOpen = $false; $script:ending = $false
    $script:list = $null; $script:about = $null; $script:presses = @()
    & $Body
    $open = $script:leftover -or $script:stream -or (Test-Path -LiteralPath $recordPath) -or (Test-OldRunning $script:old) -or (Test-OldRunning $script:oldChild)
    Write-Host "LEFT $(if ($open) { 'something' } else { 'nothing' })"
}
"""


if __name__ == "__main__":
    unittest.main()
