param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
$downloads = Join-Path $root 'downloads'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'C# compiler not found. Install .NET Framework 4.8.' }
New-Item -ItemType Directory -Force -Path $dist,$downloads | Out-Null
function Compile([string]$name,[string]$target,[string[]]$sources,[string[]]$references) {
  $params = @('/nologo',"/target:$target","/out:$(Join-Path $dist $name)")
  $params += @($references | ForEach-Object { "/r:$_" })
  $params += @($sources | ForEach-Object { Join-Path $root $_ })
  & $compiler @params
  if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $name" }
}
$refs = @('System.Web.Extensions.dll','System.Web.dll','System.Security.dll')
Compile 'SpotifyProxy.exe' 'winexe' @('SpotifyProxy.cs','ProxyConfig.cs','ProxyRunner.cs') ($refs + @('System.Windows.Forms.dll','System.Drawing.dll'))
Compile 'ImportProfile.exe' 'exe' @('ImportProfile.cs','ProxyConfig.cs','ProxyRunner.cs') $refs
if ($Test) {
  Compile 'ConfigTests.exe' 'exe' @('ConfigTests.cs','ProxyConfig.cs') $refs
  & (Join-Path $dist 'ConfigTests.exe')
  if ($LASTEXITCODE -ne 0) { throw 'Config tests failed' }
  Compile 'RunnerTests.exe' 'exe' @('RunnerTests.cs','ProxyRunner.cs') @()
  & (Join-Path $dist 'RunnerTests.exe')
  if ($LASTEXITCODE -ne 0) { throw 'Runner tests failed' }
}
$zip = Join-Path $downloads 'SpotifyProxy-v0.1.0.zip'
Compress-Archive -LiteralPath @((Join-Path $dist 'SpotifyProxy.exe'),(Join-Path $dist 'ImportProfile.exe'),(Join-Path $root 'README.md'),(Join-Path $root 'LICENSE')) -DestinationPath $zip -Force
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  SpotifyProxy-v0.1.0.zip" | Set-Content -LiteralPath (Join-Path $downloads 'SHA256SUMS.txt') -Encoding ascii
Write-Host "Built: $zip"

