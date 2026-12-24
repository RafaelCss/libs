using Nucleo.Repository;

namespace Nucleo.Libs.Tests;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 0, 1, 20)]
    [InlineData(-3, -10, 1, 20)]
    [InlineData(4, 50, 4, 50)]
    [InlineData(2, 5000, 2, 100)]
    public void Create_normalizes_untrusted_input(int? page, int? size, int expectedPage, int expectedSize)
    {
        var request = PageRequest.Create(page, size);
        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSize, request.PageSize);
    }

    [Fact]
    public void Custom_default_and_maximum()
    {
        Assert.Equal(50, PageRequest.Create(1, null, defaultPageSize: 50, maxPageSize: 500).PageSize);
        Assert.Equal(500, PageRequest.Create(1, 9999, defaultPageSize: 50, maxPageSize: 500).PageSize);
        Assert.Throws<ArgumentOutOfRangeException>(() => PageRequest.Create(1, 10, defaultPageSize: 0));
    }

    [Fact]
    public void Skip_counts_the_items_before_the_page()
    {
        Assert.Equal(40, PageRequest.Create(3, 20).Skip);
        Assert.Equal(int.MaxValue, PageRequest.Create(int.MaxValue, 100).Skip); // no overflow
    }

    [Fact]
    public void ToPagedResult_pages_an_in_memory_sequence()
    {
        var page = Enumerable.Range(1, 7).ToPagedResult(PageRequest.Create(2, 3));
        Assert.Equal([4, 5, 6], page.Items);
        Assert.Equal(7, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
    }

    [Fact]
    public void Default_request_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new[] { 1 }.ToPagedResult(default));
        Assert.Throws<ArgumentException>(() => PagedResult<int>.Empty(default));
        Assert.Empty(PagedResult<int>.Empty(PageRequest.First).Items);
    }
}
