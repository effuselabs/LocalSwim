<#
  Installs or uninstalls LocalSwim without questions, and checks what that left behind. It changes this PC, so it is
  meant for test machines. Needs an administrator.
#>
param([Parameter(Mandatory)][ValidateSet('install', 'uninstall')][string]$What, [string]$Version)
$ErrorActionPreference = 'Stop'
$app = "$env:ProgramFiles\LocalSwim"
$script:wrong = 0

function Check($what, $right) {
  "$(if ($right) { 'ok   ' } else { 'WRONG' }) $what"
  if (-not $right) { $script:wrong++ }
}
function Get-Rules { @(Get-NetFirewallRule -Group LocalSwim -ErrorAction SilentlyContinue) }
function Get-Entry { Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*' | Where-Object { $_.PSObject.Properties['DisplayName'] -and $_.DisplayName -like 'LocalSwim*' } }
function Start-Quietly($program) {
  $log = Join-Path $PSScriptRoot "out\$What.log"
  $run = Start-Process $program '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$log`"" -PassThru -Wait
  if ($run.ExitCode) { Get-Content $log -Tail 60 }
  Check "$What finished (code $($run.ExitCode))" ($run.ExitCode -eq 0)
}

if ($What -eq 'install') {
  $old = "$app\left-from-an-old-version.dll"
  $updating = Test-Path $app
  if ($updating) { Set-Content $old 'old' }
  Start-Quietly "$PSScriptRoot\out\LocalSwim-setup.exe"
  foreach ($file in 'LocalSwim.exe', 'localswim-controller.exe', 'localswim-watchdog.exe', 'localswim-setup.exe', 'localswim-downloader.exe', 'engine\llama-server.exe', 'LICENSE.txt', 'licenses\THIRD_PARTY_NOTICES.md') {
    Check "$file is there" (Test-Path "$app\$file")
  }
  if ($updating) { Check 'the old version''s file is gone' (-not (Test-Path $old)) }
  Check "Windows lists version $Version once" (@(Get-Entry).Count -eq 1 -and (Get-Entry).DisplayVersion -eq $Version)
  Check 'it is in the Start menu' (Test-Path "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\LocalSwim.lnk")
  $rules = Get-Rules
  $blocked = @($rules | Get-NetFirewallApplicationFilter | ForEach-Object Program | Sort-Object -Unique)
  Check "4 programs are blocked, in and out ($($rules.Count) rules)" ($rules.Count -eq 8 -and $blocked.Count -eq 4 -and -not ($rules | Where-Object { $_.Action -ne 'Block' -or $_.Enabled -ne 'True' }))
  Check 'the downloader is not blocked' (-not ($blocked -match 'downloader'))
  & "$app\engine\llama-server.exe" --version 2>&1 | ForEach-Object { "      $_" }
  Check 'the model server can start' ($LASTEXITCODE -eq 0)
}
else {
  Start-Quietly "$app\unins000.exe"
  # The uninstaller finishes from a copy of itself, so its last files can go a moment later.
  for ($i = 0; $i -lt 20 -and (Test-Path $app); $i++) { Start-Sleep -Milliseconds 500 }
  Check 'the folder is gone' (-not (Test-Path $app))
  if (Test-Path $app) { Get-ChildItem $app -Recurse | ForEach-Object FullName }
  Check 'the firewall rules are gone' ((Get-Rules).Count -eq 0)
  Check 'Windows no longer lists it' (@(Get-Entry).Count -eq 0)
  Check 'it is gone from the Start menu' (-not (Test-Path "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\LocalSwim.lnk"))
}
exit $script:wrong
