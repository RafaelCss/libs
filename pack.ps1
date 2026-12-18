<#
  Tests and packs every package into ./nupkgs and, optionally, publishes them.

  ./pack.ps1                               # version from Directory.Build.props
  ./pack.ps1 -Version 2.1.0-dev.1          # another version (e.g. to test locally)
  ./pack.ps1 -Publish                      # nuget.org: public and permanent (needs $env:NUGET_API_KEY)
  ./pack.ps1 -Publish -Feed github         # GitHub Packages (needs $env:GITHUB_PACKAGES_TOKEN)

  Releases normally go through the GitHub workflow (push a v<version> tag); this is the manual fallback.
#>
param(
    [string]$Version,
    [switch]$Publish,
    [ValidateSet('nuget.org', 'github')]
    [string]$Feed = 'nuget.org',
    [string]$Owner = 'RafaelCss'
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$start = Get-Date
$extra = @()
if ($Version) { $extra += "-p:Version=$Version" }

dotnet build Nucleo.Libs.slnx -c Release @extra
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

dotnet test Nucleo.Libs.slnx -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw "Tests failed; nothing was packed." }

dotnet pack Nucleo.Libs.slnx -c Release --no-build @extra
if ($LASTEXITCODE -ne 0) { throw "Pack failed." }

# Only the packages created by this run.
$packages = Get-ChildItem ./nupkgs/*.nupkg | Where-Object { $_.LastWriteTime -ge $start }
$packages | Select-Object Name

if (-not $Publish) { return }

if ($Feed -eq 'github') {
    if (-not $env:GITHUB_PACKAGES_TOKEN) { throw "Set `$env:GITHUB_PACKAGES_TOKEN (classic PAT with write:packages)." }
    $source = "https://nuget.pkg.github.com/$Owner/index.json"
    $key = $env:GITHUB_PACKAGES_TOKEN
    $symbols = @('--no-symbols')   # GitHub Packages does not accept .snupkg
}
else {
    if (-not $env:NUGET_API_KEY) { throw "Set `$env:NUGET_API_KEY to publish to nuget.org." }
    $source = 'https://api.nuget.org/v3/index.json'
    $key = $env:NUGET_API_KEY
    $symbols = @()
}

foreach ($p in $packages) {
    dotnet nuget push $p.FullName --source $source --api-key $key --skip-duplicate @symbols
    if ($LASTEXITCODE -ne 0) { throw "Failed to publish $($p.Name)." }
}
