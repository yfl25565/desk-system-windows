# 安裝、更新、移除都試一次
$ErrorActionPreference = 'Stop'
$setup = "$PSScriptRoot\..\out\DeskSystemSetup.exe"
$app = "$env:LOCALAPPDATA\Programs\DeskSystem\DeskSystem.exe"
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
function Check($name, $ok) { if (-not $ok) { throw "FAIL $name" }; "ok    $name" }
function Startup { (Get-ItemProperty $run -ErrorAction SilentlyContinue).DeskSystem }
function Install { (Start-Process $setup '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/TASKS=startup' -Wait -PassThru).ExitCode }

Check 'install' ((Install) -eq 0)
Check 'program is there' (Test-Path $app)
Check 'starts with Windows' ((Startup) -eq "`"$app`"")
Check 'start menu' (Test-Path "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\系統狀態.lnk")
if (-not (Get-Process DeskSystem -ErrorAction SilentlyContinue)) { Start-Process $app }
Start-Sleep 5
$first = Get-Process DeskSystem -ErrorAction SilentlyContinue
if (-not $first) { Get-Content "$env:APPDATA\DeskSystem\error.log" -ErrorAction SilentlyContinue }
Check 'running' ($first.Count -eq 1)
$cpu = $first.CPU; Start-Sleep 20; $first.Refresh()
"info  cpu $([math]::Round(($first.CPU - $cpu) / 20 * 100, 2))% of one core, memory $([math]::Round($first.PrivateMemorySize64 / 1MB)) MB"
Start-Process $app -Wait
Check 'only one at a time' ((Get-Process DeskSystem).Id -eq $first.Id)
Check 'settings saved' (Test-Path "$env:APPDATA\DeskSystem\settings.ini")

Check 'update while running' ((Install) -eq 0)
Check 'settings kept' (Test-Path "$env:APPDATA\DeskSystem\settings.ini")
if (-not (Get-Process DeskSystem -ErrorAction SilentlyContinue)) { Start-Process $app; Start-Sleep 3 }

Start-Process "$env:LOCALAPPDATA\Programs\DeskSystem\unins000.exe" '/VERYSILENT', '/SUPPRESSMSGBOXES' -Wait
Start-Sleep 3
Check 'stopped' (-not (Get-Process DeskSystem -ErrorAction SilentlyContinue))
Check 'files removed' (-not (Test-Path (Split-Path $app)) -and -not (Test-Path "$env:APPDATA\DeskSystem"))
Check 'startup removed' ($null -eq (Startup))
