# -*- coding: utf-8 -*-
"""O bloco `copia-JR2` do teste no tablet (ADR 0017, seção 9) com um app de mentira: o que ele aceita, o que reprova e quando para."""
import concurrent.futures, unittest

from tablet_ps import SHELL, rodar


def bloco(app=""):
    return rodar(FALSO.replace("# APP", app)).splitlines()


@unittest.skipUnless(SHELL, "sem PowerShell")
class PrimeiroPlayniteDoDia(unittest.TestCase):
    def test_o_app_que_faz_tudo_certo_passa(self):
        linhas = bloco()
        self.assertEqual([l for l in linhas if l.startswith("FAIL")], [])
        self.assertEqual(len([l for l in linhas if l.startswith("PASS")]), 7, linhas)
        self.assertEqual(linhas[-1], "LEFT nothing")

    def test_sem_copia_a_fazer_nem_conecta(self):
        """Passaria sem provar nada: o Playnite só se reabre quando faz a cópia."""
        for motivo in "$last = $today.AddMinutes(20)", "$auto = $false":
            with self.subTest(motivo):
                linhas = bloco(motivo)
                self.assertTrue(linhas[1].startswith("FAIL Playnite has a backup to make"), linhas)
                self.assertEqual(linhas[2:], ["LEFT nothing"])

    def test_cada_defeito_reprova_e_a_transmissao_sempre_acaba(self):
        """(defeito, o que reprova, o que sobra). Jogo que não congelou não recebe mais nenhum botão: o overlay não o protege."""
        defeitos = (
            ("$makes = $false", "Playnite made its backup in this stream", "nothing"),
            ("$reopens = $false", "the Playnite on screen was opened by one that has ended", "nothing"),
            ("$found = $false", "", "nothing"),
            # O defeito de 2026-12-26: o auxiliar não reconhece o jogo aberto pelo Playnite que se reabriu.
            ("$knows = $false", "the overlay froze the administrator game", "the game"),
            ("$knows = $false", "the administrator helper refused nothing", "the game"),
            ("$letsGo = $false", "the game goes on once the overlay leaves", "nothing"),
            ("$closes = $false", "the overlay closed the game", "the game"),
        )
        nomes = list(dict.fromkeys(defeito for defeito, _, _ in defeitos))
        with concurrent.futures.ThreadPoolExecutor(4) as juntos:
            saidas = dict(zip(nomes, juntos.map(bloco, nomes)))
        for defeito, texto, sobra in defeitos:
            with self.subTest(defeito, texto=texto):
                linhas = saidas[defeito]
                if texto:
                    self.assertTrue([l for l in linhas if l.startswith(f"FAIL {texto}")], linhas)
                self.assertIn("STOP", linhas)
                self.assertEqual(linhas[-1], f"LEFT {sobra}")
        self.assertNotIn("TO THE GAME", "\n".join(saidas["$knows = $false"]))
        self.assertFalse([l for l in saidas["$found = $false"] if "game" in l and l.startswith("PASS")])

    def test_roda_antes_do_caso_00_e_fora_da_lista_padrao(self):
        """O caso 00 gasta a primeira transmissão do dia, e com ela a cópia."""
        roteiro = (rodar("Get-Content -Raw -Encoding UTF8 (Join-Path $toolsFolder 'tablet_e2e.ps1')"))
        corrida = roteiro[roteiro.index("# ---- Run ---"):]
        self.assertLess(corrida.index("Invoke-BackupBlock"), corrida.index("Invoke-FindBlock"))
        self.assertNotIn("copia", roteiro[roteiro.index("param("):roteiro.index("$Rounds = 10")])
        saida = rodar(PLANO).splitlines()
        self.assertEqual(saida, ["copia-JR2: 25-JR2", "copia-JR2,JR1: 00 25-JR2 02-JR1 17-JR1 12-JR1 08-JR1 10-JR1 03-JR1 09-JR1 15-JR1 04-JR1"])


# O plano de minutos de verdade: que casos cada pedido traz. O caso 00 só entra com jogo de outro bloco.
PLANO = r"""
$source = Get-Content -Raw -Encoding UTF8 (Join-Path $toolsFolder 'tablet_e2e.ps1')
$plans = $source.Substring($source.IndexOf('$plan = [ordered]@{}'))
$plans = [scriptblock]::Create($plans.Substring(0, $plans.IndexOf('$statusFile')))
$Rounds = 1
foreach ($asked in 'copia-JR2', 'copia-JR2,JR1') { $Only = $asked -split ','; . $plans; "${asked}: $($plan.Keys -join ' ')" }
"""

# As funções de verdade do bloco; o relógio, o controle, o Playnite e o app são falsos.
FALSO = r"""
Get-ToolFunction 'Get-LastBackup', 'Invoke-BackupBlock' | ForEach-Object { . ([scriptblock]::Create($_)) }
$today = [datetime]'2026-12-27'; $script:now = $today.AddMinutes(30)
$last = [datetime]'2026-12-26T02:47:20'; $auto = $true; $makes = $true; $reopens = $true; $found = $true; $knows = $true; $letsGo = $true; $closes = $true
$games = '{"probe-game.exe":"JR2","probe-other.exe":"JR1"}' | ConvertFrom-Json; $jrMap = '{"JR2":{"right":3,"id":"id-of-jr2"}}' | ConvertFrom-Json
# APP
$script:last = $last; $script:log = "before`n"; $script:stream = $false; $script:game = ''; $script:overlay = $false; $script:presses = ''
function Get-Date { $script:now }
function Start-Sleep([double]$Seconds) { $script:now = $script:now.AddSeconds($Seconds) }
function Wait-Until([scriptblock]$Condition, [int]$TimeoutSeconds = 15) {
    $end = $script:now.AddSeconds($TimeoutSeconds)
    while (-not (& $Condition)) { if ($script:now -ge $end) { return $false }; Start-Sleep 0.5 }
    return $true
}
function Read-Shared([string]$Path) {
    if ($Path -notlike '*Playnite*config.json') { throw $Path }
    ConvertTo-Json @{ AutoBackupEnabled = $auto; LastAutoBackup = $script:last.ToString('o') }
}
function Start-Stream { $script:stream = $true; if ($makes -and $auto) { $script:last = $script:now } }
function Stop-Session { Write-Host 'STOP'; $script:stream = $false; $script:overlay = $false }
function Get-Session { if ($script:stream) { 'session' } }
function Test-PlayniteReopened { $reopens }
function Open-Game([string]$Jr, [int]$Right, [string[]]$Programs) {
    if ("$Jr $Right $Programs" -ne 'JR2 3 probe-game') { throw "$Jr $Right $Programs" }
    if ($found) { $script:game = 'runs' }
    return $found
}
function Get-ForegroundName { if ($script:game) { 'probe-game' } else { 'Playnite.FullscreenApp' } }
function Get-Process([string[]]$Name) { if ($script:game -and $Name -contains 'probe-game') { 'the process' } }
function Test-Frozen([string]$Name) { $Name -eq 'probe-game' -and $script:game -eq 'frozen' }
function Open-Overlay {
    $script:overlay = $true; $script:presses = ''
    if ($knows) { $script:game = 'frozen'; $script:log += "pause: paused`n" }
    else { $script:log += "[WARNING] pause: the process was not started by Sunshine (ancestry: probe-game 1 <- Playnite.FullscreenApp 2 <- 3 (gone))`n" }
}
function Close-Overlay { $script:overlay = $false; if ($letsGo) { $script:game = 'runs' } }
function Press([string]$Buttons, [int]$Times = 1) {
    if ($script:game -ne 'frozen') { Write-Host 'TO THE GAME' }
    $script:presses += "$Buttons "
    if ($script:presses -eq 'down a a ' -and $script:overlay -and $closes) { $script:game = ''; $script:overlay = $false }
}
function Get-LogMark { $script:log.Length }
function Get-LogSince([int]$Mark) { $script:log.Substring($Mark) }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { Write-Host "$(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail".Trim() }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) { Write-Host "CASE $Id"; & $Body }
Invoke-BackupBlock 'JR2'
Write-Host "LEFT $(if ($script:stream) { 'the stream' } elseif ($script:game) { 'the game' } else { 'nothing' })"
"""


if __name__ == "__main__":
    unittest.main()
