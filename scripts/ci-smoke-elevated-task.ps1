# TA3b: the published auxiliary installs, runs through the Task Scheduler and removes its scheduled task
# (ADR 0017), on the CI runner. Replaces the manual parts of adr0017-pr-d2c-combo-1/2 that go through the
# task. The elevated rules themselves (close, kill, freeze, refusals) are the TA3 tests.
#   1. install refuses another account (45) and a missing SID (10), and leaves nothing behind.
#   2. install copies the auxiliary to Program Files, locks the folder to administrators and registers a
#      hidden, on-demand, 30-second task that runs as the user with the highest privileges.
#   3. install twice is the same as once.
#   4. the task starts with values (RunEx, as the app does) and the auxiliary answers: 11 for a process that
#      is gone, 17 for a process Sunshine did not start (which stays alive).
#   5. uninstall removes the task and the folder, and twice is the same as once; no task can run any more.
# It writes under %ProgramFiles% and registers a task: only run it on a disposable machine (the CI runner).
param(
    [string]$ElevatedExe,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
if (-not $env:CI -and -not $Force) { throw 'Only on the CI runner (it installs a scheduled task). Use -Force on a throwaway machine.' }
if (-not (Test-Path $ElevatedExe)) { throw "Published SunshineHelper.Elevated.exe not found: $ElevatedExe" }

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'This script needs an elevated PowerShell (the install mode refuses anything else).' }

$taskName = 'SunshineHelper Close Elevated Game'
$folder = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'SunshineHelper'
$installed = Join-Path $folder 'SunshineHelper.Elevated.exe'
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$tempRoot = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { $env:TEMP }

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw $Message }
    Write-Host "ok: $Message"
}

function Invoke-Setup([string[]]$Arguments) {
    & $ElevatedExe @Arguments | Out-Null
    return $LASTEXITCODE
}

function Test-TaskExists {
    $null = & "$env:SystemRoot\System32\schtasks.exe" /Query /TN $taskName 2>&1
    return ($LASTEXITCODE -eq 0)
}

function Get-RegisteredTask {
    $service = New-Object -ComObject Schedule.Service
    $service.Connect()
    return $service.GetFolder('\').GetTask($taskName)
}

# Starts the task with values, as the app does (schtasks /Run cannot pass any), and returns its last result
# once the scheduler says it is ready again and two reads agree.
function Start-TaskWithValues([string[]]$Values) {
    $before = (Get-RegisteredTask).LastRunTime
    Start-Sleep -Seconds 2   # the scheduler keeps the last run in whole seconds
    $null = (Get-RegisteredTask).RunEx($Values, 0, 0, '')
    $deadline = (Get-Date).AddSeconds(40)
    $previous = $null
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $task = Get-RegisteredTask
        $current = if ($task.State -eq 3 -and $task.LastRunTime -gt $before) { $task.LastTaskResult } else { $null }
        if ($null -ne $current -and $current -eq $previous) { return $current }
        $previous = $current
    }
    throw "The task did not finish in 40 s (state $((Get-RegisteredTask).State))."
}

$victim = $null
try {
    # Start from nothing, whatever an earlier run left.
    $null = Invoke-Setup @('uninstall')

    # --- 1. Refusals leave nothing behind ------------------------------------------------------
    Assert-That ((Invoke-Setup @('install', 'S-1-5-21-1-2-3-4')) -eq 45) 'install for another account is refused (45)'
    Assert-That ((Invoke-Setup @('install')) -eq 10) 'install without a SID is refused (10)'
    Assert-That (-not (Test-TaskExists)) 'a refused install registers no task'
    Assert-That (-not (Test-Path $installed)) 'a refused install copies nothing'

    # --- 2. Install ----------------------------------------------------------------------------
    Assert-That ((Invoke-Setup @('install', $sid)) -eq 0) 'install exits 0'
    Assert-That (Test-Path $installed) 'the auxiliary is in Program Files'
    Assert-That ((Get-FileHash $installed).Hash -eq (Get-FileHash $ElevatedExe).Hash) 'the installed copy is the published file'
    Assert-That (-not (Test-Path (Join-Path $folder 'task.xml'))) 'the task definition file was removed'
    Assert-That (Test-TaskExists) 'the task is registered'

    $xml = (& "$env:SystemRoot\System32\schtasks.exe" /Query /TN $taskName /XML | Out-String)
    Assert-That ($xml.Contains('<RunLevel>HighestAvailable</RunLevel>')) 'the task runs with the highest privileges'
    Assert-That ($xml.Contains($sid)) 'the task runs as the account that installed it'
    Assert-That ($xml.Contains('<ExecutionTimeLimit>PT30S</ExecutionTimeLimit>')) 'the task is stopped after 30 seconds'
    Assert-That ($xml.Contains('<Hidden>true</Hidden>')) 'the task is hidden'
    Assert-That ($xml.Contains('elevated-close $(Arg0) $(Arg1) $(Arg2)')) 'the task always passes elevated-close first'
    Assert-That (-not ($xml -match '<(Time|Logon|Boot|Event|Idle|Registration|Session|Calendar)\w*Trigger')) 'the task has no trigger (on demand only)'
    Assert-That ($xml.Contains($installed)) 'the task points at the installed copy'

    $acl = (& "$env:SystemRoot\System32\icacls.exe" $folder | Out-String)
    Assert-That (-not ($acl -match '(Users|Everyone):[^\r\n]*\((F|M|W|WD|AD|DC)\)')) 'ordinary users cannot write in the install folder'
    Assert-That (($acl -match 'Administrators:[^\r\n]*\(F\)') -or ($acl -match 'SYSTEM:[^\r\n]*\(F\)')) 'administrators keep full control of the install folder'

    # --- 3. Install twice ----------------------------------------------------------------------
    Assert-That ((Invoke-Setup @('install', $sid)) -eq 0) 'install a second time exits 0'
    Assert-That (Test-TaskExists) 'the task is still registered after installing twice'

    # --- 4. The task runs with the app's values ------------------------------------------------
    $gone = Start-TaskWithValues @('close', '999999', '1')
    Assert-That ($gone -eq 11) "the task answers 11 for a process that is gone (got $gone)"

    # An elevated program that Sunshine did not start: the rules refuse it, and it stays alive.
    $victimExe = Join-Path $tempRoot 'ShTaskVictim.exe'
    Copy-Item "$env:SystemRoot\System32\cmd.exe" $victimExe -Force
    $victim = Start-Process $victimExe -ArgumentList '/c ping -n 120 127.0.0.1' -PassThru -WindowStyle Hidden
    $null = $victim.Handle
    $notSunshine = Start-TaskWithValues @('close', "$($victim.Id)", "$($victim.StartTime.ToFileTime())")
    Assert-That ($notSunshine -eq 17) "the task answers 17 for a program Sunshine did not start (got $notSunshine)"
    Assert-That (-not $victim.HasExited) 'the refused program is still running'

    # --- 5. Uninstall --------------------------------------------------------------------------
    Assert-That ((Invoke-Setup @('uninstall')) -eq 0) 'uninstall exits 0'
    Assert-That (-not (Test-TaskExists)) 'the task is gone'
    Assert-That (-not (Test-Path $installed)) 'the installed copy is gone'
    Assert-That (-not (Test-Path $folder)) 'the install folder is gone'
    $blocked = $false
    try { $null = Get-RegisteredTask } catch { $blocked = $true }
    Assert-That $blocked 'the app finds no task to start, so closing such games is not allowed'
    Assert-That ((Invoke-Setup @('uninstall')) -eq 0) 'uninstall a second time exits 0'
}
finally {
    if ($victim -and -not $victim.HasExited) { $victim.Kill() }
    $null = Invoke-Setup @('uninstall')
}

# The last native command leaves its own code on purpose; every check above throws on failure.
exit 0
