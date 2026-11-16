using Lindekilde.Blazor.Cruddy.Components;
using Lindekilde.Blazor.Cruddy.Repositories;
using Lindekilde.Blazor.Cruddy.Tests.Components;

namespace Lindekilde.Blazor.Cruddy.Tests.Repositories;

/// <summary>
/// Unit tests for <see cref="DapperRepository.GetFKeyOptionsAsync"/> using an in-memory fake connection.
/// </summary>
public class DapperRepositoryGetFKeyOptionsTests
{
    private static DapperRepository CreateRepo(FakeDbConnection connection) =>
        new(connection, "dbo", "People", "Id");

    private static Dictionary<string, object?> Row(object? id, object? display) =>
        new() { ["Id"] = id, ["Display"] = display };

    [Fact]
    public async Task GetFKeyOptions_BuildsExpectedSql()
    {
        var connection = new FakeDbConnection();
        var info = new FKeyInfo("CountryId", "dbo.Countries", "Id", "Name");

        await CreateRepo(connection).GetFKeyOptionsAsync(info, TestContext.Current.CancellationToken);

        var command = Assert.Single(connection.Commands);
        Assert.Equal("Reader", command.Kind);
        Assert.Equal("SELECT Id AS Id, Name AS Display FROM dbo.Countries ORDER BY Name", command.Sql);
    }

    [Fact]
    public async Task GetFKeyOptions_UsesCustomColumnNamesAndTable()
    {
        var connection = new FakeDbConnection();
        var info = new FKeyInfo("FK", "sales.Customers", "CustomerId", "CustomerName");

        await CreateRepo(connection).GetFKeyOptionsAsync(info, TestContext.Current.CancellationToken);

        Assert.Equal(
            "SELECT CustomerId AS Id, CustomerName AS Display FROM sales.Customers ORDER BY CustomerName",
            connection.Commands[0].Sql);
    }

    [Fact]
    public async Task GetFKeyOptions_DoesNotUseRepositorySchemaOrTable()
    {
        var connection = new FakeDbConnection();
        var repo = new DapperRepository(connection, "other", "OtherTable", "OtherKey");

        await repo.GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.Countries", "Id", "Name"), TestContext.Current.CancellationToken);

        var sql = connection.Commands[0].Sql;
        Assert.DoesNotContain("other.", sql);
        Assert.DoesNotContain("OtherTable", sql);
        Assert.DoesNotContain("OtherKey", sql);
    }

    [Fact]
    public async Task GetFKeyOptions_NoRows_ReturnsEmptyList()
    {
        var connection = new FakeDbConnection();

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetFKeyOptions_SingleRow_MapsIdAndDisplay()
    {
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row(1, "Denmark"));

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        var option = Assert.Single(result);
        Assert.Equal(1, option.Id);
        Assert.Equal("Denmark", option.Display);
    }

    [Fact]
    public async Task GetFKeyOptions_MultipleRows_PreservesOrderAndCount()
    {
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row(3, "Alpha"));
        connection.Rows.Add(Row(1, "Beta"));
        connection.Rows.Add(Row(2, "Gamma"));

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        Assert.Equal(3, result.Count);
        Assert.Equal(["Alpha", "Beta", "Gamma"], result.Select(o => o.Display));
        Assert.Equal([3, 1, 2], result.Select(o => (int)o.Id!));
    }

    [Fact]
    public async Task GetFKeyOptions_NullDisplay_MapsToNull()
    {
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row(1, null));
        connection.Rows.Add(Row(2, "Two"));

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        Assert.Null(result[0].Display);
        Assert.Equal("Two", result[1].Display);
    }

    [Fact]
    public async Task GetFKeyOptions_GuidIds_AreMapped()
    {
        var id = Guid.NewGuid();
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row(id, "Guid row"));

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        Assert.Equal(id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetFKeyOptions_StringIds_AreMapped()
    {
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row("DK", "Denmark"));
        connection.Rows.Add(Row("SE", "Sweden"));

        var result = await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Code", "Name"), TestContext.Current.CancellationToken);

        Assert.Equal(["DK", "SE"], result.Select(o => (string)o.Id!));
    }

    [Fact]
    public async Task GetFKeyOptions_ReturnsNewListOnEachCall()
    {
        var connection = new FakeDbConnection();
        connection.Rows.Add(Row(1, "One"));
        var repo = CreateRepo(connection);
        var info = new FKeyInfo("FK", "dbo.T", "Id", "Name");

        var first = await repo.GetFKeyOptionsAsync(info, TestContext.Current.CancellationToken);
        var second = await repo.GetFKeyOptionsAsync(info, TestContext.Current.CancellationToken);

        Assert.NotSame(first, second);
        Assert.Equal(2, connection.Commands.Count);
    }

    [Fact]
    public async Task GetFKeyOptions_ExecutesNoParameters()
    {
        var connection = new FakeDbConnection();

        await CreateRepo(connection).GetFKeyOptionsAsync(new FKeyInfo("FK", "dbo.T", "Id", "Name"), TestContext.Current.CancellationToken);

        Assert.Empty(connection.Commands[0].Parameters);
    }
}

