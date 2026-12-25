# -*- coding: utf-8 -*-
"""Os blocos `desktop` e `desktop-JRn` do teste no tablet (CE5) com um app de mentira: o que eles aceitam e o que reprovam."""
import concurrent.futures, unittest

from tablet_ps import SHELL, rodar


def bloco(ligado="$true", app="", chamada="Invoke-DesktopBlock"):
    return rodar(FALSO.replace("LIGADO", ligado).replace("# APP", app) + "\n" + chamada).splitlines()


def do_caso(linhas, caso):
    return "\n" + "\n".join(linhas).split(f"CASE {caso}\n")[1].split("CASE ")[0]


@unittest.skipUnless(SHELL, "sem PowerShell")
class ModoDesktop(unittest.TestCase):
    def test_o_app_que_faz_tudo_certo_passa(self):
        linhas = bloco()
        self.assertEqual([l for l in linhas if l.startswith("FAIL")], [])
        self.assertEqual([l for l in linhas if l.startswith("CASE")], [f"CASE 21{l}" for l in ("", "b", "c", "d", "e")])
        self.assertEqual([l for l in linhas if l.startswith("MOUSE")], ["MOUSE on", "MOUSE off"], "o controle volta a ser controle")

    def test_com_o_interruptor_desligado_nada_comeca(self):
        self.assertEqual([l.split(":")[0] for l in bloco(ligado="$false")], ["CASE 21", "NOTE overlay.desktopMode is off in settings.json"])

    def test_com_jogo_ele_sai_da_frente_pausado_e_o_de_administrador_recusa(self):
        for jogo in ("JR1", "JR2"):
            with self.subTest(jogo):
                linhas = bloco(chamada=f"Invoke-DesktopGameBlock {jogo}")
                self.assertEqual([l for l in linhas if l.startswith("FAIL")], [], linhas)
                self.assertEqual("PASS desktop mode: not opened: GameStays" in "\n".join(linhas), jogo == "JR2")

    def test_cada_defeito_reprova_o_caso_dele(self):
        defeitos = (
            ("$opens = $false", "21", "desktop mode: on \\("),
            ("$stuck = 'taskbar'", "21", "Windows is on the screen in the desktop mode"),
            ("$stuck = 'pointer'", "21", "Windows is on the screen in the desktop mode"),
            ("$returns = $true", "21", "nobody comes back by itself in the desktop mode"),
            ("$deafCard = $true", "21", "the mode ended by the card"),
            ("$leavesShown = $true", "21", "Windows is hidden again after the card"),
            ("$noManager = $true", "21b", "the Task Manager is in front"),
            ("$staysOnGame = $true", "21c", "the mode ended when a game starts"),
            ("$staysOnEnd = $true", "21d", "the mode ended when the stream pauses"),
            ("$leavesMinimized = $true", "21d", "Playnite is back in front, as after any pause"),
            ("$staysOnEnd = $true", "21e", "the mode ended with the stream"),
            ("$hidesAfterEnd = $true", "21e", "the PC is as before the stream"),
        )
        com_jogo = (("$runs = $true", "JR1", "JR1 is paused"), ("$forces = $true", "JR2", "desktop mode: not opened: GameStays"))
        nomes = list(dict.fromkeys(d for d, _, _ in defeitos))
        with concurrent.futures.ThreadPoolExecutor(4) as juntos:
            saidas = dict(zip(nomes, juntos.map(lambda d: bloco(app=d), nomes)))
            jogos = list(juntos.map(lambda d: bloco(app=d[0], chamada=f"Invoke-DesktopGameBlock {d[1]}"), com_jogo))
        for defeito, caso, texto in defeitos:
            with self.subTest(defeito, caso=caso):
                self.assertIn(f"\nFAIL {texto}", do_caso(saidas[defeito], caso))
        for (defeito, jogo, texto), linhas in zip(com_jogo, jogos):
            with self.subTest(defeito, jogo=jogo):
                self.assertIn(f"\nFAIL {texto}", do_caso(linhas, f"22-{jogo}"))


# As funções de verdade dos blocos; o relógio, o controle, o cartão e o app são falsos. O app escreve no log o que o de verdade escreveria.
FALSO = r"""
Get-ToolFunction 'Test-FeatureOn', 'Test-Covers', 'Invoke-CardClick', 'Set-MouseMode', 'Open-DesktopMode', 'Test-DesktopShown', 'Test-ModeOver',
    'Test-BackOnPlaynite', 'Invoke-DesktopBlock', 'Invoke-DesktopGameBlock' | ForEach-Object { . ([scriptblock]::Create($_)) }
foreach ($file in 'tablet_desktop.ps1', 'tablet_blocks.ps1') {
    $tree = [Management.Automation.Language.Parser]::ParseFile((Join-Path $toolsFolder $file), [ref]$null, [ref]$null)
    $tree.FindAll({ param($n) $n -is [Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -in '$windowsShown', '$windowsHidden', '$exitShown' }, $true) |
        ForEach-Object { . ([scriptblock]::Create($_.Extent.Text)) }
}
Add-Type -TypeDefinition 'public class ShBox { public int Right = 900, Top = 100; } public static class ShDesk { public static ShBox Front() { return new ShBox(); } public static int[] Pointer() { return new[] { 1, 1 }; } }'
$settings = [pscustomobject]@{ features = [pscustomobject]@{ flags = [pscustomobject]@{ 'overlay.desktopMode' = LIGADO } } }
$games = [pscustomobject]@{ 'um.exe' = 'JR1'; 'dois.exe' = 'JR2' }
$jrMap = [pscustomobject]@{ JR1 = [pscustomobject]@{ right = 1 }; JR2 = [pscustomobject]@{ right = 2 } }
$opens = $true; $stuck = ''; $returns = $false; $deafCard = $false; $leavesShown = $false; $noManager = $false; $staysOnGame = $false
$staysOnEnd = $false; $leavesMinimized = $false; $hidesAfterEnd = $false; $runs = $false; $forces = $false
# APP
$script:now = [datetime]'2026-12-25T20:00:00'; $script:log = "before`n"
$script:stream = $false; $script:mode = $false; $script:mouse = $false; $script:game = $null; $script:frozen = $false; $script:covers = $windowsShown
function Say([string]$Area, [string]$Text) { $script:log += "$($script:now.ToString('yyyy-MM-dd HH:mm:ss.fff')) [INFO] ${Area}: $Text`n" }
function Start-Sleep([double]$Seconds) {
    $script:now = $script:now.AddSeconds($Seconds)
    if ($script:mode -and $returns) { End-Mode 'Playnite is in front' }
}
function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $end = $script:now.AddSeconds($TimeoutSeconds)
    while (-not (& $Condition)) { if ($script:now -ge $end) { return $false }; $script:now = $script:now.AddSeconds(0.5) }
    return $true
}
function Start-Stream { $script:stream = $true; $script:covers = $windowsHidden; $script:front = 'Playnite.FullscreenApp' }
function End-Mode([string]$Why) {
    $script:mode = $false; Say 'desktop#6507' "desktop mode: off ($Why)"
    if (-not $leavesShown) { $script:covers = $windowsHidden }
}
function End-Stream {
    if ($script:mode -and -not $staysOnEnd) { End-Mode 'the stream ended'; if (-not $leavesMinimized) { $script:front = 'Playnite.FullscreenApp' } }
    $script:stream = $false; $script:covers = $(if ($hidesAfterEnd) { $windowsHidden } else { $windowsShown })
}
function Stop-Session { End-Stream; $script:game = $null }
function Suspend-Stream { End-Stream }
function Resume-Stream { Start-Stream }
function Open-Tab([int]$Index) { $script:presses = @("tab$Index") }
function Open-Overlay { $script:presses = @('overlay') }
function Close-Tab { $script:presses = @() }
function Press([string]$Buttons, [int]$Times = 1, [int]$Hold = 0) {
    if ($Buttons -eq 'start' -and $Hold -ge 750) { $script:mouse = -not $script:mouse; Write-Host "MOUSE $(if ($script:mouse) { 'on' } else { 'off' })"; return }
    $script:presses += @($Buttons) * $Times
    switch ($script:presses -join ' ') {
        'tab6 down a a' { Open-Mode }
        'overlay a' { End-Mode 'the overlay goes back to Playnite'; $script:front = 'Playnite.FullscreenApp' }
        'overlay down a a' { $script:game = $null; $script:front = 'Playnite.FullscreenApp' }
    }
}
function Open-Mode {
    if (-not $opens) { return }
    if ($script:game -eq 'dois' -and -not $forces) { Say 'desktop#6508' 'desktop mode: not opened: GameStays'; return }
    $script:mode = $true; $script:front = 'explorer'; $script:frozen = $script:game -and -not $runs
    $script:covers = 'taskbar {0}, backdrop off, pointer {1}' -f $(if ($stuck -eq 'taskbar') { 'hidden' } else { 'shown' }), $(if ($stuck -eq 'pointer') { 'hidden' } else { 'shown' })
    Say 'desktop#6507' "desktop mode: on (Playnite minimized, $(if ($script:game) { 'game minimized' } else { 'no game open' }))"
}
function Invoke-Press([string]$Buttons, [int]$Hold, [switch]$Blind) { if (-not $Blind -and $script:mouse) { throw 'the PC never saw it' }; Press $Buttons -Hold $Hold }
function Get-CardButton([string]$Id) { if ($script:mode) { [pscustomobject]@{ X = 1; Y = $(if ($Id -eq 'Back') { 1 } else { 2 }) } } }
function Invoke-StreamClick([int]$X, [int]$Y, [switch]$Pad) {
    if ($Pad -and -not $script:mouse) { throw 'the controller is not a mouse' }
    if ($Y -eq 2) { if (-not $noManager) { $script:front = 'Taskmgr'; $script:manager = $true }; return }
    if (-not $deafCard) { End-Mode 'the person chose to go back to Playnite'; $script:front = 'Playnite.FullscreenApp' }
}
function Move-ByTouch { $true }
function Invoke-Touch { $script:front = 'explorer'; $script:manager = $false }
function Send-FalseStart {
    if ($script:mode -and -not $staysOnGame) { End-Mode 'a game is starting' }
    Say 'curtain#6301' 'shown (Launch)'; Say 'curtain#6313' 'shows the way out (Launch)'
}
function Test-ExitTaken { $script:front = 'Playnite.FullscreenApp' }
function Open-Game([string]$Jr) { $script:game = $(if ($Jr -eq 'JR2') { 'dois' } else { 'um' }); $script:front = $script:game; $true }
function Test-Frozen { [bool]$script:frozen }
function Get-Process([string]$Name) { if ($Name -eq 'Taskmgr' -and $script:manager) { 'Taskmgr' } elseif ($Name -and $Name -eq $script:game) { $Name } }
function Get-Covers { $script:covers }
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Get-ForegroundName { $script:front }
function Get-Session { if ($script:stream) { 'session' } }
function Test-StreamShown { $script:stream }
function Test-PlayniteResponds { if ($script:mouse) { throw 'the controller is still a mouse' } }
function Keep-Shot { }
function Note([string]$Text) { Write-Host "NOTE $Text" }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { Write-Host "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail".Trim() }
# A case starts from the list, as a new one would: a defect in one does not decide the others.
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    Write-Host "CASE $Id"; $script:mode = $false; $script:manager = $false
    if ($script:stream) { Start-Stream }
    & $Body
}
"""


if __name__ == "__main__":
    unittest.main()
