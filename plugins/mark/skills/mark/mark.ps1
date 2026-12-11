<#
  ScreenMark - box areas of the screen, add a note; each mark becomes a bug todo.

  mark.ps1 -Mode start  -Dir <folder> [-Hotkey Ctrl+Shift+B]   start the background hotkey listener
  mark.ps1 -Mode once   -Dir <folder>                        open the overlay right now (blocks)
  mark.ps1 -Mode stop                                        stop the listener
  mark.ps1 -Mode status                                      is it running, and for which folder
  mark.ps1 -Mode selftest -Dir <folder>                      non-interactive save test
#>
param(
  [ValidateSet('once', 'start', 'stop', 'status', 'listen', 'selftest')]
  [string]$Mode = 'once',
  [string]$Dir,
  [string]$Hotkey = 'Ctrl+Shift+B'
)
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:USERPROFILE '.claude\marks'
$pidFile = Join-Path $root 'listener.pid'
$targetFile = Join-Path $root 'listener.target'
$logFile = Join-Path $root 'listener.log'
New-Item -ItemType Directory -Force $root | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Get-Listener {
  if (-not (Test-Path $pidFile)) { return $null }
  $id = 0
  if (-not [int]::TryParse((Get-Content $pidFile -Raw).Trim(), [ref]$id)) { return $null }
  $p = Get-Process -Id $id -ErrorAction SilentlyContinue
  if ($p -and $p.ProcessName -like 'powershell*') { return $p }
  return $null
}

function Stop-Listener {
  $p = Get-Listener
  if ($p) { Stop-Process -Id $p.Id -Force }
  Remove-Item $pidFile, $targetFile -ErrorAction SilentlyContinue
  return [bool]$p
}

function Import-ScreenMark {
  if ('ScreenMark.Marker' -as [type]) { return }
  Add-Type -AssemblyName System.Windows.Forms, System.Drawing
  $src = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'ScreenMark.cs'))
  Add-Type -TypeDefinition $src -ReferencedAssemblies System.Windows.Forms, System.Drawing
  [ScreenMark.Native]::MakeDpiAware()
}

function ConvertTo-HotkeySpec([string]$s) {
  $mods = 0; $vk = 0
  foreach ($part in $s.Split('+')) {
    $k = $part.Trim()
    switch ($k.ToLower()) {
      'ctrl' { $mods = $mods -bor 2 }
      'control' { $mods = $mods -bor 2 }
      'alt' { $mods = $mods -bor 1 }
      'shift' { $mods = $mods -bor 4 }
      'win' { $mods = $mods -bor 8 }
      default { $vk = [int]([System.Windows.Forms.Keys]$k) }
    }
  }
  if (-not $vk) { throw "No key in hotkey '$s'" }
  return @([uint32]$mods, [uint32]$vk)
}

function Assert-Dir {
  if (-not $script:Dir) { throw '-Dir is required for this mode' }
  $script:Dir = [IO.Path]::GetFullPath($script:Dir)
  New-Item -ItemType Directory -Force $script:Dir | Out-Null
}

switch ($Mode) {
  'once' {
    Assert-Dir
    Import-ScreenMark
    $json = [ScreenMark.Marker]::Capture($Dir)
    if ($json) {
      # Tell a running watch.sh that this one is already handled.
      [IO.File]::WriteAllText(($json -replace '\.json$', '.seen'), '')
      Write-Output "MARK $json"
    } else { Write-Output 'CANCELLED' }
  }
  'selftest' {
    Assert-Dir
    Import-ScreenMark
    Write-Output "MARK $([ScreenMark.Marker]::SelfTest($Dir))"
  }
  'listen' {
    Assert-Dir
    Import-ScreenMark
    $spec = ConvertTo-HotkeySpec $Hotkey
    [IO.File]::WriteAllText($pidFile, "$PID", $utf8)
    [IO.File]::WriteAllText($targetFile, "$Dir|$Hotkey", $utf8)
    try { $code = [ScreenMark.Listener]::Run($Dir, $spec[0], $spec[1], $Hotkey, $logFile) }
    finally {
      if ((Test-Path $pidFile) -and ((Get-Content $pidFile -Raw).Trim() -eq "$PID")) {
        Remove-Item $pidFile, $targetFile -ErrorAction SilentlyContinue
      }
    }
    exit $code
  }
  'start' {
    Assert-Dir
    $old = Get-Listener
    if ($old) {
      $prev = (Get-Content $targetFile -Raw -ErrorAction SilentlyContinue)
      Stop-Listener | Out-Null
      Write-Output "Stopped previous listener ($prev)"
    }
    $start = (Get-Item $logFile -ErrorAction SilentlyContinue).Length
    if (-not $start) { $start = 0 }
    $argList = @('-NoProfile', '-STA', '-ExecutionPolicy', 'Bypass', '-WindowStyle', 'Hidden',
      '-File', "`"$PSCommandPath`"", '-Mode', 'listen', '-Dir', "`"$Dir`"", '-Hotkey', $Hotkey)
    $p = Start-Process powershell.exe -WindowStyle Hidden -ArgumentList $argList -PassThru
    $deadline = (Get-Date).AddSeconds(20)
    $msg = $null
    while ((Get-Date) -lt $deadline) {
      Start-Sleep -Milliseconds 300
      if (Test-Path $logFile) {
        $fs = [IO.File]::Open($logFile, 'Open', 'Read', 'ReadWrite')
        try { $null = $fs.Seek($start, 'Begin'); $msg = (New-Object IO.StreamReader($fs)).ReadToEnd() } finally { $fs.Dispose() }
        if ($msg -match 'listening|ERROR') { break }
      }
      if ($p.HasExited) { break }
    }
    if ($msg -match 'listening') { Write-Output "LISTENING hotkey=$Hotkey pid=$($p.Id) dir=$Dir" }
    elseif ($msg -match 'ERROR') { Write-Output "FAILED: $($msg.Trim())"; exit 1 }
    else { Write-Output "FAILED: listener did not start (exited=$($p.HasExited)). See $logFile"; exit 1 }
  }
  'stop' {
    if (Stop-Listener) { Write-Output 'STOPPED' } else { Write-Output 'NOT RUNNING' }
  }
  'status' {
    $p = Get-Listener
    if ($p) { Write-Output "RUNNING pid=$($p.Id) target=$((Get-Content $targetFile -Raw).Trim())" }
    else { Write-Output 'NOT RUNNING' }
  }
}
