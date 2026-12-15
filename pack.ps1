<#
  Testa e empacota todas as libs em .\nupkgs (feed local) e, opcionalmente, publica.

  .\pack.ps1                              # versão do Directory.Build.props
  .\pack.ps1 -Versao 1.1.0                # outra versão
  .\pack.ps1 -Publicar                    # GitHub Packages (requer $env:GITHUB_PACKAGES_TOKEN)
  .\pack.ps1 -Publicar -Feed nuget.org    # nuget.org, público e permanente (requer $env:NUGET_API_KEY)

  O caminho normal de publicação é o workflow do GitHub (tag v<versão>); este script é a alternativa manual.
#>
param(
    [string]$Versao,
    [switch]$Publicar,
    [ValidateSet('github', 'nuget.org')]
    [string]$Feed = 'github',
    [string]$Dono = 'RafaelCss'
)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$inicio = Get-Date

dotnet test Nucleo.Libs.slnx -c Release
if ($LASTEXITCODE -ne 0) { throw "Testes falharam; nada foi empacotado." }

$extra = @()
if ($Versao) { $extra += "-p:Version=$Versao" }
dotnet pack Nucleo.Libs.slnx -c Release --no-build @extra
if ($LASTEXITCODE -ne 0) { throw "Falha no pack." }

# Só os pacotes gerados nesta execução.
$pacotes = Get-ChildItem .\nupkgs\*.nupkg | Where-Object { $_.LastWriteTime -ge $inicio }
$pacotes | Select-Object Name

if (-not $Publicar) { return }

if ($Feed -eq 'github') {
    if (-not $env:GITHUB_PACKAGES_TOKEN) { throw "Defina `$env:GITHUB_PACKAGES_TOKEN (PAT com write:packages)." }
    $fonte = "https://nuget.pkg.github.com/$Dono/index.json"
    $chave = $env:GITHUB_PACKAGES_TOKEN
    $simbolos = @('--no-symbols')   # GitHub Packages não aceita .snupkg
}
else {
    if (-not $env:NUGET_API_KEY) { throw "Defina `$env:NUGET_API_KEY para publicar no nuget.org." }
    $fonte = 'https://api.nuget.org/v3/index.json'
    $chave = $env:NUGET_API_KEY
    $simbolos = @()
}

foreach ($p in $pacotes) {
    dotnet nuget push $p.FullName --source $fonte --api-key $chave --skip-duplicate @simbolos
    if ($LASTEXITCODE -ne 0) { throw "Falha ao publicar $($p.Name)." }
}
