<#
.SYNOPSIS
  Runs the LocalSwim Phase 0 trial on this PC and records what the PC is.
.DESCRIPTION
  Downloads llama.cpp and one Qwen3-VL model into .tools (once, with checksums checked), then runs test
  tasks 1, 2 and 5 and writes the results to the results folder. After the download, nothing it starts needs the internet.
#>
param(
  [ValidateSet('2B', '4B')] [string] $Model = '4B',
  [ValidateSet('vulkan', 'cpu')] [string] $Backend = 'vulkan',
  [int] $Runs = 3,
  [string] $Tasks = '1,2,5',
  [int] $Seed = (Get-Random -Minimum 1 -Maximum 1000000),
  [string] $Results = (Join-Path $PSScriptRoot "results\$(Get-Date -Format 'yyyy-MM-dd-HHmm')-$Model")
)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue' # The progress bar makes large downloads many times slower.
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$tools = Join-Path $PSScriptRoot '.tools'
New-Item -ItemType Directory -Force $tools, $Results | Out-Null

function Get-Verified($url, $path, $sha256) {
  if (-not (Test-Path $path)) {
    Write-Host "Downloading $(Split-Path $path -Leaf)..."
    Invoke-WebRequest $url -OutFile "$path.part" -UseBasicParsing
    $actual = (Get-FileHash "$path.part" -Algorithm SHA256).Hash
    if ($actual -ne $sha256) { Remove-Item "$path.part"; throw "Checksum did not match for $url" }
    Move-Item "$path.part" $path
  }
}

# --- The programs ---
$agent = Join-Path $PSScriptRoot 'app\localswim.exe'
$checker = Join-Path $PSScriptRoot 'checker\localswim-checker.exe'
if (-not (Test-Path $agent) -or -not (Test-Path $checker)) {
  if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Programs not found. Use the ready-made download from GitHub Actions, or install the .NET 10 SDK.'
  }
  $rid = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
  dotnet publish (Join-Path $PSScriptRoot 'src\LocalSwim.Agent') -c Release -r $rid --self-contained -o (Join-Path $PSScriptRoot 'app')
  if ($LASTEXITCODE) { throw 'Build failed.' }
  dotnet publish (Join-Path $PSScriptRoot 'src\LocalSwim.Checker') -c Release -r $rid --self-contained -o (Join-Path $PSScriptRoot 'checker')
  if ($LASTEXITCODE) { throw 'Build failed.' }
}

# --- The model server ---
$serverDir = Join-Path $tools "llama-$Backend"
$server = Get-ChildItem $serverDir -Recurse -Filter 'llama-server.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $server) {
  $headers = if ($env:GH_TOKEN) { @{ Authorization = "Bearer $env:GH_TOKEN" } } else { @{} }
  # Not every release carries Windows builds, so take the newest one that does.
  $releases = Invoke-RestMethod 'https://api.github.com/repos/ggml-org/llama.cpp/releases?per_page=30' -Headers $headers
  $found = foreach ($release in $releases) {
    $asset = $release.assets | Where-Object { $_.name -match "bin-win-$Backend-x64\.zip$" -and $_.digest } | Select-Object -First 1
    if ($asset) { @{ tag = $release.tag_name; asset = $asset }; break }
  }
  if (-not $found) { throw "No llama.cpp $Backend build with a checksum in the last 30 releases." }
  $asset = $found.asset
  Write-Host "llama.cpp $($found.tag), $($asset.name), $($asset.digest)"
  $zip = Join-Path $tools $asset.name
  Get-Verified $asset.browser_download_url $zip ($asset.digest -replace '^sha256:')
  Expand-Archive $zip $serverDir -Force
  Remove-Item $zip
  $found.tag | Set-Content (Join-Path $serverDir 'version.txt')
  $server = Get-ChildItem $serverDir -Recurse -Filter 'llama-server.exe' | Select-Object -First 1
}

# --- The model ---
$repo = "Qwen/Qwen3-VL-$Model-Instruct-GGUF"
$gguf = Get-ChildItem $tools -Filter "Qwen3VL-$Model-*.gguf" | Select-Object -First 1
if (-not $gguf) {
  $file = Invoke-RestMethod "https://huggingface.co/api/models/$repo/tree/main" |
    ForEach-Object { $_ } | Where-Object { $_.path -match 'Q4_K_M\.gguf$' -and $_.path -notmatch 'mmproj' } | Select-Object -First 1
  if (-not $file) { throw "No Q4_K_M file in $repo." }
  $path = Join-Path $tools "Qwen3VL-$Model-Q4_K_M.gguf"
  Get-Verified "https://huggingface.co/$repo/resolve/main/$($file.path)" $path $file.lfs.oid
  $gguf = Get-Item $path
}

# --- What this PC is. No names, serial numbers or user details. ---
# Win32_VideoController reports at most 4 GB, so graphics memory comes from the driver's registry entry.
$gpuKey = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}\0*'
$gpus = @(Get-ItemProperty $gpuKey -ErrorAction SilentlyContinue | Where-Object DriverDesc | ForEach-Object {
  [ordered]@{ name = $_.DriverDesc; memoryGB = [math]::Round(($_.'HardwareInformation.qwMemorySize' -as [long]) / 1GB, 1); driver = $_.DriverVersion }
})
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
[ordered]@{
  windows = (Get-CimInstance Win32_OperatingSystem).Caption + ' ' + [Environment]::OSVersion.Version
  processor = $cpu.Name.Trim(); cores = $cpu.NumberOfCores
  memoryGB = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB, 1)
  graphics = $gpus
  # The quotes matter: Windows PowerShell attaches file and drive details, including the user name, to a bare Get-Content.
  llamaCpp = "$(Get-Content (Join-Path $serverDir 'version.txt') -ErrorAction SilentlyContinue)"; backend = $Backend
  model = $gguf.Name; modelSha256 = (Get-FileHash $gguf.FullName -Algorithm SHA256).Hash.ToLower()
} | ConvertTo-Json -Depth 4 | Tee-Object (Join-Path $Results 'pc.json')

# --- The trial ---
& $checker --agent $agent --server $server.FullName --model $gguf.FullName --out $Results --runs $Runs --tasks $Tasks --seed $Seed
$code = $LASTEXITCODE
Write-Host "Results: $Results"
exit $code
