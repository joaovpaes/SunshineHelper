# -*- coding: utf-8 -*-
"""O que aparece na tela do PC durante o teste no tablet: o vigia (tools/tablet_front.ps1) e o bloco "cortina" (E23)."""
import json, unittest

from tablet_ps import SHELL, TOOLS, rodar


def olhares(*linhas):
    """Linhas do tablet_front.ps1: (segundo, maior intervalo em ms, "programa=%,programa=%")."""
    return "\n".join(f"2026-01-02 10:00:{s:06.3f};{intervalo};{tela}" for s, intervalo, tela in linhas)


def vigia(texto, de="10:00:00", ate="10:00:10"):
    """Measure-ScreenWatch sobre as linhas, com a cortina, o fundo, o Playnite e o JR1 permitidos."""
    return json.loads(rodar(f"""
$looks = Read-ScreenLooks @'
{texto}
'@
ConvertTo-Json -Depth 5 (Measure-ScreenWatch $looks @('SunshineHelper', 'backdrop', 'Playnite.FullscreenApp', 'JR1') ([datetime]'2026-01-02 {de}') ([datetime]'2026-01-02 {ate}'))"""))


@unittest.skipUnless(SHELL, "sem PowerShell")
class VigiaDaTela(unittest.TestCase):
    """E23: qual programa aparece na tela, do começo da transmissão até o jogo fechar (tablet_front.ps1)."""

    def test_so_o_que_pode(self):
        m = vigia(olhares((0, 16, "SunshineHelper=100"), (1, 20, "Playnite.FullscreenApp=100"), (2, 16, "JR1=98.5,backdrop=1.5"),
                          (9.5, 16, "Playnite.FullscreenApp=100")))
        self.assertEqual((m["complete"], m["longestGapMs"], m["shown"], m["flashes"]), (True, 20, [], []))

    def test_intruso_soma_as_linhas_seguidas_e_guarda_a_maior_parte(self):
        m = vigia(olhares((0, 16, "SunshineHelper=100"), (2, 16, "steamwebhelper=20,SunshineHelper=80"),
                          (2.5, 16, "steamwebhelper=35,backdrop=65"), (3, 16, "JR1=100"),
                          (6, 16, "steamwebhelper=5,JR1=95"), (6.2, 16, "JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual([(i["program"], i["ms"], i["share"]) for i in m["shown"]], [("steamwebhelper", 1000, 35), ("steamwebhelper", 200, 5)])
        self.assertTrue(m["shown"][0]["at"].startswith("10:00:02"))

    def test_piscada_de_menos_de_50_ms_vai_a_parte(self):
        m = vigia(olhares((0, 16, "JR1=100"), (2, 16, "explorer(taskbar)=4,JR1=96"), (2.04, 16, "JR1=100"),
                          (3, 16, "explorer(taskbar)=4,JR1=96"), (3.05, 16, "JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual([i["ms"] for i in m["flashes"]], [40])
        self.assertEqual([i["ms"] for i in m["shown"]], [50])

    def test_so_conta_dentro_do_periodo(self):
        # Antes de a transmissão começar e depois do fim, a área de trabalho pode aparecer: ninguém vê.
        texto = olhares((0, 16, "explorer(desktop)=100"), (2, 16, "SunshineHelper=100"), (7.9, 16, "JR1=100"), (8, 16, "explorer(desktop)=100"))
        self.assertEqual(vigia(texto, "10:00:02", "10:00:08")["shown"], [])
        self.assertEqual([i["ms"] for i in vigia(texto, "10:00:01.5", "10:00:08.25")["shown"]], [500, 250])

    def test_desenho_por_cima_de_outra_ferramenta_nao_e_janela(self):
        m = vigia(olhares((0, 16, "~osd=100,JR1=100"), (9.5, 16, "JR1=100")))
        self.assertEqual((m["shown"], m["drawnOver"]), ([], ["osd"]))

    def test_vigia_que_parou_ou_piscou_nao_prova_nada(self):
        cheio = [(s, 16, "JR1=100") for s in range(11)]
        self.assertTrue(vigia(olhares(*cheio))["complete"])
        self.assertFalse(vigia(olhares(*cheio[:6]))["complete"])                                # morreu no meio
        self.assertFalse(vigia(olhares(*cheio[4:]))["complete"])                                # começou tarde
        self.assertFalse(vigia(olhares(*cheio[:5], (5, 900, "JR1=100"), *cheio[6:]))["complete"])  # 0,9 s sem olhar
        self.assertFalse(vigia(olhares(*cheio[:5], (5, 16, "?=100"), *cheio[6:]))["complete"])  # não conseguiu ler a tela
        self.assertFalse(vigia("")["complete"])

    def test_parte_da_tela_que_cada_janela_mostra(self):
        def partes(*janelas):
            pilha = "\n".join(f"$pile.Add((New-Object ShWindow -Property @{{ Name = '{n}'; Left = {l}; Top = {t}; Right = {r}; Bottom = {b}; Covers = ${c} }}))"
                              for n, l, t, r, b, c in janelas)
            return rodar(f". '{TOOLS / 'tablet_front.ps1'}'\n$pile = New-Object 'System.Collections.Generic.List[ShWindow]'\n{pilha}\n"
                         "[ShFront]::Describe($pile, 1000, 500)")
        self.assertEqual(partes(("cortina", 0, 0, 1000, 500, "true"), ("loja", 100, 100, 600, 400, "true")), "cortina=100")
        self.assertEqual(partes(("loja", 0, 0, 500, 500, "true"), ("jogo", 0, 0, 1000, 500, "true"), ("mesa", 0, 0, 1000, 500, "true")), "jogo=50,loja=50")
        # Cortina ainda clareando: aparece, e o que está atrás dela também.
        self.assertEqual(partes(("cortina", 0, 0, 1000, 500, "false"), ("loja", 250, 125, 750, 375, "true"), ("fundo", 0, 0, 1000, 500, "true")),
                         "cortina=100,fundo=75,loja=25")
        self.assertEqual(partes(("fora", -500, 0, 0, 500, "true"), ("borda", 0, 0, 1000, 1, "true"), ("jogo", 0, 0, 1000, 500, "true")), "borda=0.2,jogo=99.8")
        self.assertEqual(partes(("ponto", 0, 0, 20, 20, "true"), ("jogo", 0, 0, 1000, 500, "true")), "jogo=99.9")  # < 0,2%: fora


BLOCO = r"""
Get-ToolFunction 'Test-NoWindows', 'Invoke-CurtainRound', 'Invoke-CurtainBlock' |
    ForEach-Object { . ([scriptblock]::Create($_)) }
$jrMap = '{"JR1":{"right":3}}' | ConvertFrom-Json; $games = '{"probe-game.exe":"JR1"}' | ConvertFrom-Json
$results = New-Object System.Collections.Generic.List[object]; $Rounds = ROUNDS; $script:n = 0; $script:said = @()
function Test-Case([string]$Id, [string]$Title, [scriptblock]$Body) {
    $script:current = New-RunCase $Id $Title; $script:n++
    & $Body; $results.Add($script:current)
}
function Check([string]$Name, [bool]$Ok, [string]$Detail = '') { $script:current.Checks.Add((New-Check $(if ($Ok) { 'PASS' } else { 'FAIL' }) $Name $Detail)) }
function Note([string]$Text) { $script:current.Checks.Add((New-Check 'VER' $Text)) }
function Invoke-Block([scriptblock]$Body) { & $Body }
function Watch-Front([scriptblock]$Body) { & $Body | Out-Null; Read-ScreenLooks (SCREEN) }
function Get-LogMark { 0 }
function Get-LogSince { "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff') [INFO] channel#1001: request answered: op 'session-start', ok True`ncurtain#6301: shown (Connect)`ncurtain#6301: shown (Close)`ncurtain#6302: left: x" }
function Get-LogTime { (Get-Date).AddSeconds(-1) }
function Wait-Until([scriptblock]$Condition) { [bool](& $Condition) }
function Start-Stream { }
function Open-Game { $true }
function Open-Overlay { $script:said += 'overlay' }
function Press([string]$Buttons, [int]$Times = 1, [int]$Hold = 0) { $script:said += $Buttons }
function Get-ForegroundName { 'Playnite.FullscreenApp' }
function Get-Session { $true }
function Stop-Session { $script:said += 'quit' }
function Start-Sleep { }
function Write-Host { }
$coveredUntilStopped = 'curtain'
Invoke-CurtainBlock 'JR1'
ConvertTo-Json -Depth 4 @{ said = $script:said; cases = @($results | ForEach-Object { @{ id = $_.Id; result = (Get-CaseResult $_.Checks) } }) }
"""


@unittest.skipUnless(SHELL, "sem PowerShell")
class BlocoDaCortina(unittest.TestCase):
    """E23: o bloco das 10 voltas roda de verdade; só o tablet, o jogo e a tela são falsos."""

    def rodar_bloco(self, voltas, tela):
        linhas = "'" + "'; '".join(["{0};16;" + tela, "{1};16;" + tela]) + "'"
        tela_ps = f"@({linhas.replace('; ', ', ')} -join \"`n\") -f (Get-Date).AddSeconds(-2).ToString('yyyy-MM-dd HH:mm:ss.fff'), (Get-Date).ToString('yyyy-MM-dd HH:mm:ss.fff')"
        return json.loads(rodar(BLOCO.replace("ROUNDS", str(voltas)).replace("SCREEN", tela_ps)))

    def test_dez_voltas_alternando_o_jeito_de_fechar(self):
        d = self.rodar_bloco(10, "JR1=100")
        self.assertEqual([c["id"] for c in d["cases"]], [f"18-JR1-{i:02}" for i in range(1, 11)])
        self.assertEqual({c["result"] for c in d["cases"]}, {"pass"})
        self.assertEqual((d["said"].count("view,y"), d["said"].count("quit")), (5, 10))

    def test_janela_estranha_reprova_e_para_na_terceira_seguida(self):
        d = self.rodar_bloco(10, "JR1=80,steamwebhelper=20")
        self.assertEqual([c["result"] for c in d["cases"]], ["fail"] * 3)


if __name__ == "__main__":
    unittest.main()
