# The box on the PC's top-left corner while tablet_e2e.ps1 runs: title, case, progress bar, time and warnings. Its own
# process, fed by the status file the test writes. It never takes the focus and is left out of screen captures, so it
# does not disturb what the test compares. Colors and sizes come from the Sunrise DS tokens, in the Windows theme.
param([Parameter(Mandatory)][string]$StatusFile, [Parameter(Mandatory)][int]$ParentId, [string]$CancelFile,
    [switch]$Visible)   # -Visible: let screen captures see it (only to check the look)

Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
Add-Type -Namespace Sh -Name Window -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern int GetWindowLong(System.IntPtr window, int index);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern int SetWindowLong(System.IntPtr window, int index, int value);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(System.IntPtr window, uint affinity);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool SetWindowPos(System.IntPtr window, System.IntPtr after, int x, int y, int w, int h, uint flags);
'@

$tokens = Get-Content (Join-Path $PSScriptRoot '..\.claude\skills\sunrise-ds\tokens\tokens.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$light = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize' -ErrorAction SilentlyContinue).AppsUseLightTheme -eq 1
$theme = if ($light) { $tokens.color.light } else { $tokens.color.dark }
function C([string]$Name) { $theme.$Name.'$value' }
function Px($Token) { [double]($Token.'$value' -replace 'px') }
$s2 = Px $tokens.space.'2'; $s4 = Px $tokens.space.'4'; $s6 = Px $tokens.space.'6'
$body = Px $tokens.fontSize.Body; $title = Px $tokens.fontSize.'TV.Body'

[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        WindowStyle="None" ResizeMode="NoResize" ShowInTaskbar="False" ShowActivated="False" Topmost="True" Focusable="False"
        Left="$s6" Top="$s6" Width="340" SizeToContent="Height" Background="$(C Surface)" FontFamily="Segoe UI">
  <Border BorderBrush="$(C Accent)" BorderThickness="$(Px $tokens.space.'1'),0,0,0" Padding="$s4">
    <StackPanel>
      <TextBlock x:Name="Title" FontFamily="Bahnschrift" FontSize="$title" Foreground="$(C Text)" TextWrapping="Wrap"/>
      <TextBlock x:Name="Case" FontSize="$body" Foreground="$(C TextDim)" TextWrapping="Wrap" Margin="0,$s2,0,0"/>
      <ProgressBar x:Name="Bar" Height="$s2" Margin="0,$s2,0,0" Minimum="0" Maximum="100" BorderThickness="0"
                   Foreground="$(C Accent)" Background="$(C LineStrong)"/>
      <TextBlock x:Name="Time" FontSize="$body" Foreground="$(C TextDim)" Margin="0,$s2,0,0"/>
      <TextBlock x:Name="Failures" FontSize="$body" Foreground="$(C Danger)" Margin="0,$s2,0,0" Visibility="Collapsed"/>
      <TextBlock x:Name="Alert" FontSize="$body" Foreground="$(C Warn)" TextWrapping="Wrap" Margin="0,$s2,0,0"/>
    </StackPanel>
  </Border>
</Window>
"@
$window = [Windows.Markup.XamlReader]::Load((New-Object System.Xml.XmlNodeReader $xaml))
$ui = @{}; foreach ($name in 'Title', 'Case', 'Bar', 'Time', 'Failures', 'Alert') { $ui[$name] = $window.FindName($name) }
$script:doneAt = $null

function Update-Box {
    try { $status = Get-Content -LiteralPath $StatusFile -Raw -Encoding UTF8 | ConvertFrom-Json } catch { return }   # mid-write
    $ui.Case.Text = $status.case
    $ui.Bar.Value = $status.percent
    $elapsed = (Get-Date) - [datetime]$status.started
    $ui.Time.Text = "{0} de {1} casos · {2:hh\:mm\:ss} · faltam cerca de {3} min" -f $status.done, $status.total, $elapsed, $status.minutesLeft
    $ui.Failures.Visibility = if ($status.failures) { 'Visible' } else { 'Collapsed' }
    $ui.Failures.Text = "$($status.failures) caso(s) com falha até agora"
    if ($status.phase -eq 'done') {
        $ui.Title.Text = 'Teste automatizado concluído'
        $ui.Bar.Value = 100; $ui.Alert.Text = 'Pode usar o PC.'
        $ui.Time.Text = "Durou {0:hh\:mm\:ss}" -f [TimeSpan]::FromSeconds($status.seconds)
        if (-not $script:doneAt) { $script:doneAt = Get-Date }
        return
    }
    $ui.Title.Text = 'Teste automatizado em execução'
    $ui.Alert.Text = if ($status.phase -eq 'cancelled' -or ($CancelFile -and (Test-Path $CancelFile))) {
        'Cancelando: encerrando a sessão e devolvendo o PC. Aguarde.'
    } else { "Não use o PC, o tablet nem outro controle.`nPara cancelar: segure Ctrl + Shift + Q." }
}

$window.Add_SourceInitialized({
    $handle = (New-Object System.Windows.Interop.WindowInteropHelper $window).Handle
    # Never active (0x08000000) and out of Alt+Tab (0x80); excluded from captures (0x11).
    [Sh.Window]::SetWindowLong($handle, -20, ([Sh.Window]::GetWindowLong($handle, -20) -bor 0x08000080)) | Out-Null
    if (-not $Visible) { [Sh.Window]::SetWindowDisplayAffinity($handle, 0x11) | Out-Null }
    $script:handle = $handle
})
$timer = New-Object System.Windows.Threading.DispatcherTimer
$timer.Interval = [TimeSpan]::FromMilliseconds(500)
$timer.Add_Tick({
    Update-Box
    # Back above whatever went full screen, without taking the focus (no move, no size, no activate).
    [Sh.Window]::SetWindowPos($script:handle, [IntPtr](-1), 0, 0, 0, 0, 0x13) | Out-Null
    $orphan = -not (Get-Process -Id $ParentId -ErrorAction SilentlyContinue)
    if ($orphan -or ($script:doneAt -and ((Get-Date) - $script:doneAt).TotalSeconds -gt 20)) { $window.Close() }
})
$window.Add_Loaded({ Update-Box; $timer.Start() })
$window.ShowDialog() | Out-Null
