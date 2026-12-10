<#
Spike S1 (descartável): cortina x jogos de referência JR1 a JR4. Não faz parte do app.
Mostra uma janela preta (sem ativação, sem clique, sempre à frente) e, a cada 500 ms, anota num log:
 - a janela em primeiro plano (processo) e se é a cortina (a cortina NUNCA deve ser);
 - o estado de tela cheia segundo o Windows (SHQueryUserNotificationState: 3 = Direct3D exclusivo, 2 = tela cheia/ocupado);
 - a janela do jogo cobre o monitor inteiro (sem borda) ou não;
 - as APIs gráficas carregadas pelo processo em primeiro plano (d3d9/d3d11/d3d12/vulkan-1/opengl32).
Uso: powershell -File tools\spike_s1_cortina.ps1 -Rotulo JR1 -Segundos 90 [-SemCortina] [-CortinaSegundos 45]
  -CortinaSegundos N: a cortina some depois de N segundos (simula "o destino está à frente"); 0 = fica até o fim.
Saída: spike-s1-<Rotulo>.log na pasta atual (só leitura do sistema; não altera nada).
#>
param([string]$Rotulo = 'JR?', [int]$Segundos = 90, [switch]$SemCortina, [int]$CortinaSegundos = 0)
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Windows.Forms; using System.Drawing;
public class Cortina : Form {
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var p = base.CreateParams;
    p.ExStyle |= 0x08000000 | 0x00000020 | 0x00000080 | 0x00000008; return p; } } // NOACTIVATE|TRANSPARENT|TOOLWINDOW|TOPMOST
  public Cortina() { FormBorderStyle = FormBorderStyle.None; BackColor = Color.Black; ShowInTaskbar = false;
    StartPosition = FormStartPosition.Manual; Bounds = Screen.PrimaryScreen.Bounds; }
}
public static class W {
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int s);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
'@
$log = "spike-s1-$Rotulo.log"
"inicio $(Get-Date -Format o) rotulo=$Rotulo cortina=$(-not $SemCortina)" | Set-Content $log -Encoding utf8
$c = $null
if (-not $SemCortina) { $c = New-Object Cortina; $c.Show() }
$meuPid = $PID; $fim = (Get-Date).AddSeconds($Segundos); $tela = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$cortinaFechada = $false; $apis = 'd3d9', 'd3d11', 'd3d12', 'vulkan-1', 'opengl32'; $vistos = @{}; $cortinaFoco = 0
while ((Get-Date) -lt $fim) {
  [System.Windows.Forms.Application]::DoEvents()
  if ($c -and -not $cortinaFechada -and $CortinaSegundos -gt 0 -and ((Get-Date) -gt $fim.AddSeconds($CortinaSegundos - $Segundos))) { $c.Close(); $cortinaFechada = $true; 'cortina fechada' | Add-Content $log -Encoding utf8 }
  $h = [W]::GetForegroundWindow(); $fpid = [uint32]0; [void][W]::GetWindowThreadProcessId($h, [ref]$fpid)
  $proc = Get-Process -Id $fpid -ErrorAction SilentlyContinue
  $r = New-Object W+RECT; [void][W]::GetWindowRect($h, [ref]$r)
  $cobre = ($r.L -le $tela.Left -and $r.T -le $tela.Top -and $r.R -ge $tela.Right -and $r.B -ge $tela.Bottom)
  $q = 0; [void][W]::SHQueryUserNotificationState([ref]$q)
  $ehCortina = ($fpid -eq $meuPid); if ($ehCortina) { $cortinaFoco++ }
  $mods = ''
  if ($proc -and -not $ehCortina) {
    try { $mods = ($proc.Modules | Where-Object { $apis -contains ($_.ModuleName -replace '\.dll$', '').ToLower() } | ForEach-Object ModuleName | Sort-Object -Unique) -join ',' } catch { $mods = '(sem acesso: processo elevado?)' }
    if ($mods) { $vistos[$proc.ProcessName] = $mods }
  }
  "{0:HH:mm:ss.fff} fg={1} cortinaNoFoco={2} cobreMonitor={3} QUNS={4} apis={5}" -f (Get-Date), $proc.ProcessName, $ehCortina, $cobre, $q, $mods | Add-Content $log -Encoding utf8
  Start-Sleep -Milliseconds 500
}
if ($c -and -not $cortinaFechada) { $c.Close() }
"--- resumo ---" | Add-Content $log -Encoding utf8
"vezes em que a cortina ficou com o foco: $cortinaFoco (esperado 0)" | Add-Content $log -Encoding utf8
$vistos.GetEnumerator() | ForEach-Object { "{0}: {1}" -f $_.Key, $_.Value } | Add-Content $log -Encoding utf8
Write-Host "Pronto: $log"
