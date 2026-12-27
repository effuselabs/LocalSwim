<#
.SYNOPSIS
  Runs the ten single-step tasks on this PC. docs/plan/single-step-tasks.md describes them.
.DESCRIPTION
  It takes over the mouse and keyboard until it ends. Moving the mouse or pressing Esc stops the run it is on, and that
  run then counts as not passed. To stop everything, close this window.
  Windows asks for an administrator once, to add the firewall rules that keep LocalSwim off the internet.
.PARAMETER Kit
  A folder with "app" (LocalSwim and its driver) and "checker" inside.
.PARAMETER Tools
  A folder that holds llama-server.exe and the 4B model, such as prototype\.tools after a Phase 0 trial.
#>
param(
  [Parameter(Mandatory)] [string] $Kit,
  [Parameter(Mandatory)] [string] $Tools,
  [int] $Runs = 20,
  [string] $Tasks = 'single',
  [int] $Seed = (Get-Random -Minimum 1 -Maximum 1000000),
  [string] $Results = (Join-Path $Kit "results\$(Get-Date -Format 'yyyy-MM-dd-HHmm')")
)
$ErrorActionPreference = 'Stop'

function Find-One($folder, $name) {
  $found = Get-ChildItem $folder -Recurse -Filter $name | Select-Object -First 1
  if (-not $found) { throw "$name was not found in $folder." }
  $found.FullName
}
$app = (Resolve-Path (Join-Path $Kit 'app')).Path
$server = Find-One $Tools 'llama-server.exe'
$model = Find-One $Tools '*4B*Q4_K_M.gguf'
if ((Get-FileHash $model -Algorithm SHA256).Hash -ne '66358cb18bb6b3b1b6675aa412c7a88ef01d228f481184d13668e5201c730a0a') { throw 'This is not the model that the app downloads.' }
if (Get-Process notepad -ErrorAction SilentlyContinue) { throw 'Save your notes and close Notepad first. The checker closes Notepad after every run.' }

$programs = @("$app\LocalSwim.exe", "$app\localswim-controller.exe", "$app\localswim-watchdog.exe", $server)
$blocked = @(Get-NetFirewallRule -Group LocalSwim -ErrorAction SilentlyContinue | Get-NetFirewallApplicationFilter | ForEach-Object Program)
if ($programs | Where-Object { $blocked -notcontains $_ }) {
  Write-Host 'Windows will now ask for an administrator, to block the internet access of LocalSwim.'
  $setup = Start-Process "$app\localswim-setup.exe" 'block-internet', "`"$server`"" -Verb RunAs -WindowStyle Hidden -Wait -PassThru
  if ($setup.ExitCode) { throw 'The firewall rules could not be added.' }
}

# A long trial must not end in a dark or locked screen. This lasts only as long as the script.
$awake = Add-Type -PassThru -Name Awake -Namespace LocalSwim -MemberDefinition '[DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint state);'
[void] $awake::SetThreadExecutionState([uint32] 2147483651) # Keep on, screen and system.
try {
  New-Item -ItemType Directory -Force $Results | Out-Null
  & (Join-Path $Kit 'checker\localswim-checker.exe') --agent "$app\localswim-app-driver.exe" --server $server --model $model --out $Results --tasks $Tasks --runs $Runs --seed $Seed --timeout 120
  $code = $LASTEXITCODE
}
finally { [void] $awake::SetThreadExecutionState([uint32] 2147483648) }
Write-Host "Results: $Results"
exit $code
