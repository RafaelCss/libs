using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nucleo.Repository;
using Nucleo.Repository.EntityFrameworkCore;

namespace Nucleo.Libs.Tests;

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
}

public sealed class StoreContext(DbContextOptions<StoreContext> o) : DbContext(o)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
}

public sealed record ProductName(int Id, string Name);

public sealed class ProductsStartingWith : Specification<Product>
{
    public ProductsStartingWith(string prefix) => Where(p => p.Name.StartsWith(prefix)).OrderBy(p => p.Name);
}

public sealed class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _root;

    public RepositoryTests()
    {
        _connection.Open();
        _root = new ServiceCollection()
            .AddDbContext<StoreContext>(o => o.UseSqlite(_connection))
            .AddNucleoRepositories<StoreContext>()
            .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = _root.CreateScope();
        scope.ServiceProvider.GetRequiredService<StoreContext>().Database.EnsureCreated();
    }

    private IServiceProvider Scope() => _root.CreateScope().ServiceProvider;

    private async Task SeedAsync(params string[] names)
    {
        var sp = Scope();
        var category = new Category { Name = "Office" };
        await sp.GetRequiredService<IRepository<Product>>()
            .AddRangeAsync(names.Select((n, i) => new Product { Name = n, Price = i + 1, Category = category }));
        await sp.GetRequiredService<IUnitOfWork>().CommitAsync();
    }

    [Fact]
    public async Task Injected_repository_and_unit_of_work_repository_save_together()
    {
        var sp = Scope();
        var repository = sp.GetRequiredService<IRepository<Product>>();
        var uow = sp.GetRequiredService<IUnitOfWork>();

        repository.Add(new Product { Name = "Pen", Price = 2 });
        await uow.Repository<Product>().AddAsync(new Product { Name = "Pencil", Price = 1 });
        Assert.Equal(2, await uow.CommitAsync());

        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        Assert.Equal(2, await read.CountAsync());
        Assert.True(await read.AnyAsync(p => p.Name == "Pencil"));
        Assert.Equal("Pen", (await read.GetByIdAsync(1))?.Name);
    }

    [Fact]
    public async Task ExistsAsync_checks_the_primary_key()
    {
        await SeedAsync("Pen");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        Assert.True(await read.ExistsAsync(1));
        Assert.False(await read.ExistsAsync(99));
        await Assert.ThrowsAsync<ArgumentException>(() => read.ExistsAsync(new object[] { 1, 2 }));
    }

    [Fact]
    public async Task Specification_filters_orders_and_includes()
    {
        await SeedAsync("Pencil", "Eraser", "Pen");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();

        var spec = Specification.For<Product>()
            .Where(p => p.Name.StartsWith("Pen"))
            .Include(p => p.Category)
            .OrderByDescending(p => p.Name)
            .AsNoTracking();

        var products = await read.ListAsync(spec);
        Assert.Equal(["Pencil", "Pen"], products.Select(p => p.Name));
        Assert.All(products, p => Assert.Equal("Office", p.Category?.Name));
        Assert.Equal(2, await read.CountAsync(spec));
        Assert.True(await read.AnyAsync(spec));
        Assert.Equal("Pen", (await read.FirstOrDefaultAsync(new ProductsStartingWith("Pen")))?.Name);
    }

    [Fact]
    public async Task Specification_with_string_include_and_ThenBy()
    {
        await SeedAsync("B", "A", "B");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();

        var spec = Specification.For<Product>().Include("Category").OrderBy(p => p.Name).ThenByDescending(p => p.Id);
        var products = await read.ListAsync(spec);

        Assert.Equal([(2, "A"), (3, "B"), (1, "B")], products.Select(p => (p.Id, p.Name)));
        Assert.NotNull(products[0].Category);
    }

    [Fact]
    public async Task Projection_returns_only_the_selected_fields()
    {
        await SeedAsync("Pen", "Pencil");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();

        var spec = Specification.For<Product>().OrderBy(p => p.Name).Select(p => new ProductName(p.Id, p.Name));
        Assert.Equal([new ProductName(1, "Pen"), new ProductName(2, "Pencil")], await read.ListAsync(spec));
        Assert.Equal(new ProductName(1, "Pen"), await read.FirstOrDefaultAsync(spec));
    }

    [Fact]
    public async Task GetPagedAsync_returns_the_page_and_the_total()
    {
        await SeedAsync("A", "B", "C", "D", "E");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        var spec = Specification.For<Product>().OrderBy(p => p.Name);

        var page = await read.GetPagedAsync(spec, page: 2, pageSize: 2);
        Assert.Equal(["C", "D"], page.Items.Select(p => p.Name));
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.True(page.HasPreviousPage);
        Assert.True(page.HasNextPage);

        var last = await read.GetPagedAsync(spec.Select(p => p.Name), page: 3, pageSize: 2);
        Assert.Equal(["E"], last.Items);
        Assert.False(last.HasNextPage);
    }

    [Fact]
    public async Task Specification_paging_uses_Skip_and_Take()
    {
        await SeedAsync("A", "B", "C", "D");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        var products = await read.ListAsync(Specification.For<Product>().OrderBy(p => p.Name).Paginate(2, 3));
        Assert.Equal(["D"], products.Select(p => p.Name));
    }

    [Fact]
    public async Task Empty_page_when_nothing_matches()
    {
        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        var page = await read.GetPagedAsync(Specification.For<Product>().OrderBy(p => p.Id), 1, 10);
        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalPages);
        Assert.False(page.HasNextPage);
    }

    [Fact]
    public async Task ToPagedResultAsync_pages_any_query()
    {
        await SeedAsync("A", "B", "C", "D", "E");
        var db = Scope().GetRequiredService<StoreContext>();
        var query = db.Set<Product>().Where(p => p.Name != "A").OrderBy(p => p.Name).Select(p => p.Name);

        var page = await query.ToPagedResultAsync(PageRequest.Create(2, 3));
        Assert.Equal(["E"], page.Items);
        Assert.Equal(4, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(3, page.PageSize);

        // Past the end: no rows, but the total still comes back.
        var beyond = await query.ToPagedResultAsync(PageRequest.Create(9, 3));
        Assert.Empty(beyond.Items);
        Assert.Equal(4, beyond.TotalCount);
    }

    [Fact]
    public async Task GetPagedAsync_takes_a_PageRequest()
    {
        await SeedAsync("A", "B", "C");
        var read = Scope().GetRequiredService<IReadRepository<Product>>();
        var page = await read.GetPagedAsync(Specification.For<Product>().OrderBy(p => p.Name), PageRequest.Create(2, 2));
        Assert.Equal(["C"], page.Items.Select(p => p.Name));
    }

    [Fact]
    public async Task DeleteWhereAsync_deletes_right_away()
    {
        await SeedAsync("Pen", "Pencil", "Eraser");
        var deleted = await Scope().GetRequiredService<IRepository<Product>>().DeleteWhereAsync(p => p.Name.StartsWith("Pen"));
        Assert.Equal(2, deleted);
        Assert.Equal(1, await Scope().GetRequiredService<IReadRepository<Product>>().CountAsync());
    }

    [Fact]
    public async Task Transaction_with_error_saves_nothing()
    {
        var uow = Scope().GetRequiredService<IUnitOfWork>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.ExecuteInTransactionAsync(async ct =>
        {
            uow.Repository<Product>().Add(new Product { Name = "A" });
            await uow.CommitAsync(ct);
            throw new InvalidOperationException("failed");
        }));

        Assert.Equal(0, await Scope().GetRequiredService<IReadRepository<Product>>().CountAsync());
    }

    [Fact]
    public async Task Transaction_that_succeeds_saves()
    {
        var uow = Scope().GetRequiredService<IUnitOfWork>();
        await uow.ExecuteInTransactionAsync(ct =>
        {
            uow.Repository<Product>().Add(new Product { Name = "B" });
            return Task.CompletedTask;
        });
        Assert.Equal(1, await Scope().GetRequiredService<IReadRepository<Product>>().CountAsync());
    }

    [Fact]
    public async Task DiscardChanges_reverts_pending_changes_without_detaching()
    {
        var uow = Scope().GetRequiredService<IUnitOfWork>();
        var repository = uow.Repository<Product>();
        repository.Add(new Product { Name = "Original", Price = 10 });
        await uow.CommitAsync();

        var product = (await repository.FindAsync(x => x.Name == "Original")).Single();
        product.Price = 99;
        repository.Add(new Product { Name = "Discarded" });
        uow.DiscardChanges();

        Assert.Equal(10, product.Price);
        Assert.Equal(0, await uow.CommitAsync());
        Assert.Equal(1, await repository.CountAsync());
    }

    [Fact]
    public void Specification_evaluator_works_on_in_memory_lists()
    {
        var products = new[] { new Product { Id = 1, Name = "B" }, new Product { Id = 2, Name = "A" }, new Product { Id = 3, Name = "C" } };
        var spec = Specification.For<Product>().Where(p => p.Name != "C").OrderBy(p => p.Name).Select(p => p.Id);
        Assert.Equal([2, 1], SpecificationEvaluator.Apply(products.AsQueryable(), spec));
    }

    [Fact]
    public void ThenBy_without_OrderBy_is_an_error()
        => Assert.Throws<InvalidOperationException>(() => Specification.For<Product>().ThenBy(p => p.Id));

    [Fact]
    public void PagedResult_maps_items_and_keeps_paging()
    {
        var page = new PagedResult<int>([1, 2], page: 1, pageSize: 2, totalCount: 3).Map(i => i.ToString());
        Assert.Equal(["1", "2"], page.Items);
        Assert.Equal(2, page.TotalPages);
    }

    public void Dispose()
    {
        _root.Dispose();
        _connection.Dispose();
    }
}
