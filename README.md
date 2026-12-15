# Bibliotecas compartilhadas (Nucleo)

Código transversal usado em vários projetos (BXHub, dfe-sync, Fiscal.ESocial...), mantido fora deles
e distribuído como pacote NuGet.

| Pacote | Camada que usa | O que tem |
|---|---|---|
| `Nucleo.Mediator` | Application / Api | `IRequest`, `IRequestHandler`, `IMediator`, pipeline, `AddNucleoMediator` |
| `Nucleo.Repository` | Domain / Application | `IRepository<T>`, `IReadRepository<T>`, `IUnitOfWork` (sem ORM) |
| `Nucleo.Repository.EntityFrameworkCore` | Infrastructure | `EfRepository`, `EfUnitOfWork`, `AddNucleoRepositories<TContext>` |

Todas têm alvo `net8.0` e `net10.0`.

## Gerar os pacotes

```powershell
cd C:\Projetos\libs
.\pack.ps1            # roda os testes e gera .nupkg em .\nupkgs (ignorado pelo Git)
.\pack.ps1 -Versao 1.0.1
```

## Publicar (GitHub Packages, privado)

O caminho normal é pelo GitHub Actions (`.github/workflows/publish.yml`): todo push roda os testes, e
uma tag `v<versão>` também empacota e publica em `https://nuget.pkg.github.com/RafaelCss/index.json`.

```powershell
git tag v1.0.1
git push origin v1.0.1
```

Manualmente (PAT clássico com `write:packages`):

```powershell
$env:GITHUB_PACKAGES_TOKEN = "<token>"
.\pack.ps1 -Versao 1.0.1 -Publicar
```

Uma versão publicada não pode ser substituída: sempre suba o número (SemVer: quebra de API = major).

O nuget.org também funciona (`.\pack.ps1 -Publicar -Feed nuget.org` com `$env:NUGET_API_KEY`), mas ali o
pacote fica público e não pode ser apagado, só ocultado. Confira antes se o prefixo `Nucleo` está livre;
se não estiver, troque `NucleoPackagePrefix` em `Directory.Build.props`.

## Usar num projeto

O `nuget.config` do projeto consumidor declara o feed **sem** credenciais:

```xml
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="nucleo-github" value="https://nuget.pkg.github.com/RafaelCss/index.json" />
  </packageSources>
</configuration>
```

Cada máquina guarda a credencial uma vez, fora do repositório (PAT com `read:packages`):

```powershell
dotnet nuget update source nucleo-github --username RafaelCss --password "<token>" `
  --configfile "$env:APPDATA\NuGet\NuGet.Config"
```

> Se o comando disser que a fonte não existe nesse arquivo, use `dotnet nuget add source <url> -n nucleo-github ...`
> com os mesmos parâmetros.

No GitHub Actions do projeto consumidor, use o `GITHUB_TOKEN` do próprio workflow. Antes, libere o acesso
em cada pacote: *Package settings → Manage Actions access → Add repository*.

```yaml
- run: dotnet nuget update source nucleo-github --username ${{ github.actor }} --password ${{ secrets.GITHUB_TOKEN }} --store-password-in-clear-text
```

### Testar uma versão antes de publicar

```powershell
.\pack.ps1 -Versao 1.1.0-dev.1
dotnet nuget add source C:\Projetos\libs\nupkgs -n nucleo-local   # uma vez, no NuGet.Config do usuário
```

## Regras

- Sem dependência de projeto específico: nada de entidades, nomes ou configurações de um sistema.
- Contratos separados da implementação (`Nucleo.Repository` × `...EntityFrameworkCore`), para o
  domínio não depender de infraestrutura.
- Toda mudança com teste em `tests/Nucleo.Libs.Tests` e versão nova (SemVer: quebra de API = major).
