<#
  Builds LocalSwim-setup.exe from this repository. Needs Windows, PowerShell 7 and the .NET 10 SDK.
  Everything it downloads has a fixed version and checksum.
#>
param([string]$Version = '0.1.0', [switch]$OnlyPack) # OnlyPack uses the files from the last build, to try an update.
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot

$llama = @{ url = 'https://github.com/ggml-org/llama.cpp/releases/download/b13723/llama-b13723-bin-win-vulkan-x64.zip'; sha256 = '739307e99597efa807d3690d4a3ead65d5a2239006b55f6073b507b4a58776a0' }
$inno = @{ url = 'https://api.nuget.org/v3-flatcontainer/tools.innosetup/7.1.0/tools.innosetup.7.1.0.nupkg'; sha256 = 'aad15c662593c6f5656457a5c001f4591babd72820cacf63f9706d4af5d93b75' }

function Get-Checked($item, $folder) {
  New-Item -ItemType Directory -Force downloads | Out-Null
  $zip = "downloads/$(Split-Path $item.url -Leaf).zip"
  if (-not (Test-Path $zip)) { Invoke-WebRequest $item.url -OutFile $zip }
  $actual = (Get-FileHash $zip -Algorithm SHA256).Hash
  if ($actual -ne $item.sha256) { Remove-Item $zip; throw "Wrong checksum for $($item.url): $($actual.ToLower())" }
  Expand-Archive $zip $folder -Force
}

if (-not $OnlyPack) {
  Remove-Item stage, out, tools -Recurse -Force -ErrorAction SilentlyContinue
  Get-Checked $llama tools/llama
  Get-Checked $inno tools/inno
  foreach ($p in 'App.Windows', 'Controller', 'Watchdog', 'Setup', 'Downloader') {
    dotnet publish "../src/LocalSwim.$p" -c Release -r win-x64 --self-contained -o stage -p:Version=$Version -p:DebugType=none
    if ($LASTEXITCODE) { throw "LocalSwim.$p did not build." }
  }

  # Only the model server and what it loads, not llama.cpp's other programs.
  New-Item -ItemType Directory stage/engine | Out-Null
  $from = (Get-ChildItem tools/llama -Recurse -Filter llama-server.exe | Select-Object -First 1).DirectoryName
  Copy-Item "$from/llama-server.exe", "$from/*.dll" stage/engine

  Get-ChildItem $from | ForEach-Object Name | Join-String -Separator ', '

  # llama.cpp needs Microsoft's C++ runtime, which a new PC may not have. Microsoft allows shipping these files with an app.
  $vs = & "${env:ProgramFiles(x86)}/Microsoft Visual Studio/Installer/vswhere.exe" -latest -products * -property installationPath
  $runtime = Get-ChildItem "$vs/VC/Redist/MSVC/*/x64/Microsoft.VC*.CRT" | Sort-Object FullName | Select-Object -Last 1
  if (-not $runtime) { throw 'The C++ runtime files were not found. Install Visual Studio with C++.' }
  Copy-Item "$runtime/msvcp140*.dll", "$runtime/vcruntime140*.dll" stage/engine

  # License texts for everything inside.
  Copy-Item ../LICENSE stage/LICENSE.txt
  $licenses = New-Item -ItemType Directory stage/licenses
  Copy-Item ../THIRD_PARTY_NOTICES.md $licenses
  Copy-Item ../src/LocalSwim.App/Assets/BarlowSemiCondensed-OFL.txt $licenses
  # llama.cpp's own program lists the licenses of what is inside it.
  $list = & "$from/llama.exe" licenses
  if ($LASTEXITCODE -or -not ($list -match 'The ggml authors')) { throw 'llama.cpp did not list its licenses.' }
  $list | Set-Content "$licenses/llama.cpp.txt"
  $list | Select-String '^License for|Copyright \(c\)' | ForEach-Object Line
  Copy-Item llama.cpp-other-licenses.txt $licenses
  Get-ChildItem $from -Filter 'LICENSE*' | ForEach-Object { Copy-Item $_ "$licenses/llama.cpp-$($_.Name).txt" }
  $packages = (dotnet nuget locals global-packages --list) -replace '^global-packages: '
  foreach ($name in 'avalonia.angle.windows.natives', 'skiasharp', 'harfbuzzsharp') {
    $found = Get-ChildItem "$packages/$name/*/*" -File | Where-Object Name -match 'licen|notice'
    if (-not $found) { throw "No license text in $name." }
    $found | ForEach-Object { Copy-Item $_ "$licenses/$name-$($_.BaseName).txt" }
  }
}

$iscc = Get-ChildItem tools/inno -Recurse -Filter ISCC.exe | Select-Object -First 1
& $iscc.FullName "/DVersion=$Version" LocalSwim.iss
if ($LASTEXITCODE) { throw 'The installer did not build.' }
Get-ChildItem stage/licenses | ForEach-Object { "$($_.Name): $(Select-String -Path $_ -Pattern 'Copyright' | Select-Object -First 1 | ForEach-Object Line)" }
Get-ChildItem out | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB) } }
Pop-Location
