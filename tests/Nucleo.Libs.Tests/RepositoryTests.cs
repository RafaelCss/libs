using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nucleo.Repository;
using Nucleo.Repository.EntityFrameworkCore;

namespace Nucleo.Libs.Tests;

public sealed class Produto
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }
}

public sealed class LojaContext(DbContextOptions<LojaContext> o) : DbContext(o)
{
    public DbSet<Produto> Produtos => Set<Produto>();
}

public sealed class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _conn = new("DataSource=:memory:");
    private readonly ServiceProvider _root;

    public RepositoryTests()
    {
        _conn.Open();
        _root = new ServiceCollection()
            .AddDbContext<LojaContext>(o => o.UseSqlite(_conn))
            .AddNucleoRepositories<LojaContext>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var s = _root.CreateScope();
        s.ServiceProvider.GetRequiredService<LojaContext>().Database.EnsureCreated();
    }

    private IServiceProvider Escopo() => _root.CreateScope().ServiceProvider;

    [Fact]
    public async Task Repositorio_injetado_e_o_da_unidade_de_trabalho_gravam_juntos()
    {
        var sp = Escopo();
        var repo = sp.GetRequiredService<IRepository<Produto>>();
        var uow = sp.GetRequiredService<IUnitOfWork>();

        repo.Add(new Produto { Nome = "Caneta", Preco = 2 });
        uow.Repository<Produto>().Add(new Produto { Nome = "Lápis", Preco = 1 });
        Assert.Equal(2, await uow.CommitAsync());

        var leitura = Escopo().GetRequiredService<IReadRepository<Produto>>();
        Assert.Equal(2, await leitura.CountAsync());
        Assert.True(await leitura.AnyAsync(p => p.Nome == "Lápis"));
        Assert.Equal("Caneta", (await leitura.GetByIdAsync(1))?.Nome);
    }

    [Fact]
    public async Task Transacao_com_erro_nao_grava_nada()
    {
        var uow = Escopo().GetRequiredService<IUnitOfWork>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.ExecuteInTransactionAsync(async ct =>
        {
            uow.Repository<Produto>().Add(new Produto { Nome = "A" });
            await uow.CommitAsync(ct);
            throw new InvalidOperationException("falhou");
        }));

        Assert.Equal(0, await Escopo().GetRequiredService<IReadRepository<Produto>>().CountAsync());
    }

    [Fact]
    public async Task Transacao_com_sucesso_grava()
    {
        var uow = Escopo().GetRequiredService<IUnitOfWork>();
        await uow.ExecuteInTransactionAsync(ct =>
        {
            uow.Repository<Produto>().Add(new Produto { Nome = "B" });
            return Task.CompletedTask;
        });
        Assert.Equal(1, await Escopo().GetRequiredService<IReadRepository<Produto>>().CountAsync());
    }

    [Fact]
    public async Task DiscardChanges_desfaz_pendencias_sem_desanexar()
    {
        var sp = Escopo();
        var uow = sp.GetRequiredService<IUnitOfWork>();
        var repo = uow.Repository<Produto>();
        repo.Add(new Produto { Nome = "Original", Preco = 10 });
        await uow.CommitAsync();

        var p = (await repo.FindAsync(x => x.Nome == "Original")).Single();
        p.Preco = 99;
        repo.Add(new Produto { Nome = "Descartado" });
        uow.DiscardChanges();

        Assert.Equal(10, p.Preco);
        Assert.Equal(0, await uow.CommitAsync());
        Assert.Equal(1, await repo.CountAsync());
    }

    public void Dispose()
    {
        _root.Dispose();
        _conn.Dispose();
    }
}
