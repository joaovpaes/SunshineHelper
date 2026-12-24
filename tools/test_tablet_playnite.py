# -*- coding: utf-8 -*-
"""O teste no tablet com um Playnite falso: abrir só o jogo certo (D-E2E-JOGO-ERRADO) e a vista da lista (D-E2E-VISTA-GRADE)."""
import json, tempfile, unittest

from tablet_ps import SHELL, rodar


ABRIR = r"""
Get-ToolFunction 'Get-LastGameStart', 'Test-LastStart', 'Get-SelectedGame', 'Test-Selected', 'Select-Game', 'Find-Game', 'Open-Game', 'Invoke-FindBlock' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$list = LIST; $jrMap = 'MAP' | ConvertFrom-Json; $stateDir = 'none'
# A list that starts over for each try. $Slow: the presses, from the first to the last, that arrive only $Lag seconds later.
function New-List([int[]]$Logos = @(), [int[]]$Slow = @(0, 0), [double]$Lag = 0, [bool]$Late = $false, [string]$Other = '') {
    $script:logos = $Logos; $script:slow = $Slow; $script:lag = $Lag; $script:late = $Late; $script:other = $Other
    $script:now = [datetime]::Today.AddHours(12); $script:last = $script:now; $script:way = New-Object System.Collections.Queue
    $script:at = 0; $script:log = "STALE`n"; $script:unread = ''; $script:presses = 0; $script:page = 0
    $script:said = @(); $script:checks = @(); $script:ended = 0
}
# Playnite writes one line for each game it selects, unless the game has a logo; $Late: it is read only after the next one.
function Show {
    if ($script:logos -contains $script:at) { return }
    $line = "$($script:now.ToString('dd-MM HH:mm:ss.fff'))|WARN |Probe:Image not found: C:\ExtraMetadata\Games\$($list[$script:at])\Logo.png`n"
    if ($script:late) { $script:log += $script:unread; $script:unread = $line } else { $script:log += $line }
}
function Receive([string]$Button) {
    $to = $script:at + $(switch ($Button) { 'right' { 1 } 'left' { -1 } default { 0 } })
    if ($to -ne $script:at -and $to -ge 0 -and $to -lt $list.Count) { $script:at = $to; Show }
    if ($Button -eq 'a' -and ++$script:page % 2 -eq 0) {   # the first A only opens the game's page
        $game = if ($script:other) { $script:other } else { $list[$script:at] }
        $script:said += $game; $script:log += "x|INFO |GamesEditor:Starting Probe, $game, ActivityId`n"
    }
}
# The clock of the test: presses on their way arrive in order, each at its time.
function Step-Clock([double]$Seconds) {
    $until = $script:now.AddSeconds($Seconds)
    while ($script:way.Count -and $script:way.Peek().At -le $until) { $next = $script:way.Dequeue(); $script:now = $next.At; Receive $next.Button }
    $script:now = $until
}
function Get-Date { $script:now }
function Start-Sleep([double]$Seconds) { Step-Clock $Seconds }
function Wait-Until([scriptblock]$Condition, [int]$Seconds) {
    foreach ($i in 0..($Seconds * 2)) { if (& $Condition) { return $true }; Step-Clock 0.5 }
    return $false
}
function Press([string]$Buttons, [int]$Times = 1) {
    foreach ($i in 1..$Times) {
        $script:presses++
        $lag = if ($script:presses -ge $script:slow[0] -and $script:presses -le $script:slow[1]) { $script:lag } else { 0.05 }
        $at = $script:now.AddSeconds($lag)
        if ($at -lt $script:last) { $at = $script:last }
        $script:last = $at; $script:way.Enqueue(@{ At = $at; Button = $Buttons })
        Step-Clock 0.3
    }
}
function Get-PlayniteLog { $script:log }
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:checks += "$Ok $Name" }
function Reset-PlayniteList { $script:at = 0; Show }
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) { & $Body }
function Start-Stream { }
function Stop-Session { $script:ended++ }
function Get-LogMark { 0 }
function Get-LogSince { '' }
function Get-ForegroundName { 'probe' }
NEWLIST
try { $ok = ACTION } catch { $ok = $_.Exception.Message }
ConvertTo-Json @{ ok = $ok; opened = @($script:said); checks = $script:checks; ended = $script:ended }
"""


TOQUES = r"""& {
    $count = @{ few = @{ right = 0; none = 0; wrong = 0 }; all = @{ right = 0; none = 0; wrong = 0 } }
    foreach ($lag in 0.7, 1.4, 1.9) { foreach ($logos in @(), @(2), @(4)) { foreach ($first in 1..9) { foreach ($many in 1, 2, 99) {
        New-List -Logos $logos -Slow $first, ($first + $many - 1) -Lag $lag
        try { [void](Open-Game 'JR2' 3 @('probe')) } catch { }   # another game started: counted below
        $what = if (-not $script:said) { 'none' } elseif ($script:said[0] -eq $list[3]) { 'right' } else { 'wrong' }
        $count[$(if ($many -gt 2) { 'all' } else { 'few' })][$what]++
    } } } }
    $count
}"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class JogoCerto(unittest.TestCase):
    """D-E2E-JOGO-ERRADO: o roteiro só abre o jogo que o jr-map.json diz; na dúvida, não abre nada."""

    IDS = [f"{i:08x}-0000-0000-0000-000000000000" for i in range(20)]

    def rodar(self, acao, mapa, antiga="", lista=""):
        linha = f"01-01 00:00:00.000|WARN |Probe:C:\\ExtraMetadata\\Games\\{antiga}\\Logo.png" if antiga else ""
        codigo = ABRIR
        for de, para in (("LIST;", "@('" + "','".join(self.IDS) + "');"), ("MAP", json.dumps(mapa)),
                         ("STALE", linha), ("NEWLIST", f"New-List {lista}"), ("ACTION", acao)):
            codigo = codigo.replace(de, para)
        return json.loads(rodar(codigo))

    def abrir(self, posicao, jogo, mapa_com_id=True, **como):
        mapa = {"JR2": {"right": posicao, **({"id": jogo} if mapa_com_id else {})}}
        return self.rodar(f"Open-Game 'JR2' {posicao} @('probe')", mapa, **como)

    def test_na_posicao_do_mapa(self):
        d = self.abrir(3, self.IDS[3])
        self.assertEqual((d["ok"], d["opened"]), (True, [self.IDS[3]]))

    def test_longe_na_lista(self):
        self.assertEqual(self.abrir(15, self.IDS[15])["opened"], [self.IDS[15]])

    def test_primeiro_da_lista(self):
        self.assertEqual(self.abrir(0, self.IDS[0])["opened"], [self.IDS[0]])

    def test_jogo_novo_empurrou_a_lista_procura_adiante(self):
        self.assertEqual(self.abrir(3, self.IDS[5])["opened"], [self.IDS[5]])

    def test_jogo_nao_achado_nao_abre_nada(self):
        d = self.abrir(5, self.IDS[2])
        self.assertEqual((d["ok"], d["opened"]), (False, []))
        self.assertTrue(d["checks"][0].startswith("False"))

    def test_mapa_sem_o_jogo_nao_abre_nada(self):
        self.assertEqual(self.abrir(3, self.IDS[3], mapa_com_id=False)["opened"], [])

    def test_linha_antiga_do_jogo_nao_conta(self):
        """O jogo jogado por último aparece no log antes da busca, e o primeiro da lista, com logo, não aparece."""
        self.assertEqual(self.abrir(3, self.IDS[3], antiga=self.IDS[3], lista="-Logos 0")["opened"], [self.IDS[3]])

    def test_linha_lida_com_atraso_nao_abre_o_vizinho(self):
        self.assertEqual(self.abrir(3, self.IDS[3], lista="-Late $true")["opened"], [])

    def test_vizinhos_com_logo_nao_atrapalham(self):
        self.assertEqual(self.abrir(5, self.IDS[5], lista="-Logos 4, 6")["opened"], [self.IDS[5]])

    def test_toques_atrasados_nunca_abrem_outro_jogo(self):
        """243 situações: toques que chegam até 2 s depois, com e sem vizinho que não aparece no log."""
        d = self.rodar(TOQUES, {"JR2": {"right": 3, "id": self.IDS[3]}})["ok"]
        self.assertEqual(d["few"], {"right": 162, "none": 0, "wrong": 0}, "um ou dois atrasados: sempre acha o certo")
        self.assertEqual(d["all"]["wrong"], 0, "todos atrasados: pode desistir, nunca errar")

    def test_playnite_iniciou_outro_jogo_o_teste_inteiro_para(self):
        d = self.abrir(3, self.IDS[3], lista=f"-Other '{self.IDS[9]}'")
        self.assertEqual(d["ok"], "CANCELLED")
        self.assertTrue(d["checks"][-1].startswith("False"))

    def test_antes_de_tudo_acha_todos_os_jogos_sem_abrir_nenhum(self):
        mapa = {"JR1": {"right": 3, "id": self.IDS[3]}, "JR2": {"right": 9, "id": self.IDS[9]}}
        d = self.rodar("Invoke-FindBlock @('JR1', 'JR2')", mapa)
        self.assertNotEqual(d["ok"], "CANCELLED")
        self.assertEqual((d["opened"], d["ended"]), ([], 1))
        self.assertEqual([x[:4] for x in d["checks"]], ["True", "True"])

    def test_faltou_um_jogo_o_teste_para_antes_de_abrir_qualquer_um(self):
        mapa = {"JR1": {"right": 9, "id": self.IDS[2]}, "JR2": {"right": 9, "id": self.IDS[9]}}
        d = self.rodar("Invoke-FindBlock @('JR1', 'JR2')", mapa)
        self.assertEqual((d["ok"], d["opened"], d["ended"]), ("CANCELLED", [], 1))


# Uma sessão de verdade do tablet_e2e.ps1 (Start-Stream e Stop-Session) com um Playnite falso: na lista, o B troca a fileira
# pela grade; com algo aberto por cima, só fecha. A vista vai para o arquivo dele quando ele fecha. Depois de um jogo, a lista fica
# nele ("game"), e a tela não se parece com a do começo em nenhuma das duas vistas.
VISTA = r"""
Get-ToolFunction 'Test-RowView', 'Open-PlayniteList', 'Reset-PlayniteList', 'Restore-ListView', 'Start-Stream', 'Stop-Session', 'Restore-PersonView', 'Compare-ScreenPrint', 'Read-Shared' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$stateDir = 'PASTA'; $listSettings = 'PASTA/fullscreenConfig.json'; $DesktopFirst = $false; $script:seen = @()
$jrMap = '{"listReset":{"press":["ls","a"]}}' | ConvertFrom-Json
function Save-Playnite { [IO.File]::WriteAllText($listSettings, "{`"HorizontalLayout`":$("$script:row".ToLower())}") }
function Get-ScreenPrint { , [int[]](@($(if ($script:row) { 10 } else { 200 }) + $(if ($script:game) { 50 } else { 0 })) * 40) }
function Press([string]$Buttons, [int]$Times = 1) {
    foreach ($i in 1..$Times) { if ($Buttons -eq 'b') { if ($script:above) { $script:above = $false } else { $script:row = -not $script:row } } }
}
function Invoke-Stream { $script:above = $false; $script:game = $false; $script:streams++ }
function Invoke-Cleanup { Save-Playnite }
function Get-Process { }
function Invoke-Quit { Save-Playnite }
function Get-LogMark { 0 }
function Get-LogSince { "op 'session-start', ok True backdrop: shown curtain#1: left backdrop: taken down" }
function Wait-Until([scriptblock]$Condition) { [bool](& $Condition) }
function Get-Session { $true }
function Test-StreamShown { $true }
function Get-ForegroundName { 'Playnite.FullscreenApp' }
foreach ($name in 'Check', 'Note', 'Start-Sleep', 'Test-Applied', 'Test-Restored') { Set-Item "function:$name" { } }
$script:row = $VIEW; Save-Playnite; $personRow = $script:row
foreach ($state in STATES) {
    Start-Stream; $script:seen += $script:row
    $script:above = $state -eq 'above'; $script:game = $state -eq 'game'; Stop-Session 'here'; $script:seen += $script:row
}
$before = $script:streams; Restore-PersonView
ConvertTo-Json @{ seen = $script:seen; end = Test-RowView; extra = $script:streams - $before }
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class VistaDaLista(unittest.TestCase):
    """D-E2E-VISTA-GRADE: "direita N vezes" só vale na fileira; na grade, não passa do fim da linha."""

    def sessoes(self, fileira, *estados):
        with tempfile.TemporaryDirectory() as pasta:
            codigo = VISTA
            for de, para in (("PASTA", pasta), ("VIEW", str(fileira).lower()),
                             ("STATES", "@('" + "', '".join(estados) + "')")):
                codigo = codigo.replace(de, para)
            d = json.loads(rodar(codigo))
        self.assertEqual(d["seen"][::2], [True] * len(estados), "ao procurar um jogo, sempre a fileira")
        self.assertEqual(d["end"], fileira, "no fim do teste, a vista da pessoa")
        return d["seen"][1::2], d["extra"]   # a vista ao encerrar cada uma; transmissões a mais para devolvê-la

    def test_sessao_sem_jogo_nao_troca_a_vista(self):
        self.assertEqual(self.sessoes(True, "list", "list", "list"), ([True] * 3, 0))

    def test_com_algo_aberto_por_cima_da_lista_tambem_nao(self):
        self.assertEqual(self.sessoes(True, "above", "list", "above"), ([True] * 3, 0))

    def test_quem_usa_a_grade_a_tem_de_volta(self):
        self.assertEqual(self.sessoes(False, "list", "above", "list"), ([False] * 3, 0))

    def test_depois_de_um_jogo_a_tela_nao_diz_a_vista_e_uma_transmissao_curta_a_devolve(self):
        for fileira in True, False:
            self.assertEqual(self.sessoes(fileira, "list", "game")[1], 1)


if __name__ == "__main__":
    unittest.main()
