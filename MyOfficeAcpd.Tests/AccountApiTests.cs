using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MyOfficeAcpd.Tests;

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlTestFixture>;

[Collection("sql")]
public sealed class AccountApiTests(SqlTestFixture fx)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public async Task Create_ThenGetByLocation_ReturnsSameAccount()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var create = await PostCreateAsync(client, "create-01", "測試使用者", "demo@example.com");
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.NotNull(create.Headers.Location);

        using var get = await client.GetAsync(create.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var body = await get.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal("demo@example.com", body.Email);
    }

    [Fact]
    public async Task IdempotentReplay_Returns200_SingleRow()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var first = await PostCreateAsync(client, "create-02", "測試使用者", "demo@example.com");
        var created = await first.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await PostCreateAsync(client, "create-02", "測試使用者", "demo@example.com");
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var replay = await second.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);
        Assert.Equal(created!.Id, replay!.Id);
        Assert.Equal(1, await fx.CountAccountsAsync());
    }

    [Fact]
    public async Task SameKeyDifferentContent_Returns409()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        await PostCreateAsync(client, "create-03", "A", "a@example.com");
        using var conflict = await PostCreateAsync(client, "create-03", "B", "b@example.com");
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(1, await fx.CountAccountsAsync());
    }

    [Fact]
    public async Task InvalidEmailThenFix_DoesNotConsumeKey()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var bad = await PostCreateAsync(client, "create-04", "X", "bad-email");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal(0, await fx.CountAccountsAsync());

        using var good = await PostCreateAsync(client, "create-04", "X", "x@example.com");
        Assert.Equal(HttpStatusCode.Created, good.StatusCode);
    }

    [Fact]
    public async Task Update_WritesAuditLog_OnceForDuplicatePut()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var create = await PostCreateAsync(client, "u-01", "Old", "old@example.com");
        var account = await create.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);

        using var put1 = await PutAsync(client, account!.Id, "New", "new@example.com");
        Assert.Equal(HttpStatusCode.OK, put1.StatusCode);
        Assert.Equal(1, await fx.CountAuditLogsAsync());

        using var put2 = await PutAsync(client, account.Id, "New", "new@example.com");
        Assert.Equal(HttpStatusCode.OK, put2.StatusCode);
        Assert.Equal(1, await fx.CountAuditLogsAsync());

        var row = await fx.GetAccountAsync(account.Id);
        Assert.Equal(("New", "new@example.com"), row);
    }

    [Fact]
    public async Task ListFilters_ReturnExpectedCounts()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        await PostCreateAsync(client, "l1", "Lin A", "office.a@mail.com");
        await PostCreateAsync(client, "l2", "Lin B", "other@mail.com");
        await PostCreateAsync(client, "l3", "Amy", "office.c@mail.com");

        var all = await GetListAsync(client);
        Assert.Equal(3, all.Count);

        var byName = await GetListAsync(client, name: "lin");
        Assert.Equal(2, byName.Count);

        var byEmail = await GetListAsync(client, email: "office");
        Assert.Equal(2, byEmail.Count);

        var both = await GetListAsync(client, name: "lin", email: "office");
        Assert.Single(both);
    }

    [Fact]
    public async Task Delete_ThenGetPutDelete_Return404()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var create = await PostCreateAsync(client, "d1", "Del", "d@example.com");
        var account = await create.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);

        using var del = await client.DeleteAsync($"/api/myofficeacpd/{account!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/myofficeacpd/{account.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PutAsync(client, account.Id, "X", "x@example.com")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/myofficeacpd/{account.Id}")).StatusCode);
    }

    [Fact]
    public async Task DeleteThenReplayPost_Returns409_NotInList()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var create = await PostCreateAsync(client, "d2", "Del", "d@example.com");
        var account = await create.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);
        await client.DeleteAsync($"/api/myofficeacpd/{account!.Id}");

        using var replay = await PostCreateAsync(client, "d2", "Del", "d@example.com");
        Assert.Equal(HttpStatusCode.Conflict, replay.StatusCode);
        Assert.Empty(await GetListAsync(client));
    }

    [Fact]
    public async Task Update_WhenAuditInsertBlocked_RollsBackAccount()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        using var create = await PostCreateAsync(client, "rb-1", "Keep", "keep@example.com");
        var account = await create.Content.ReadFromJsonAsync<AccountDto>(JsonOptions);

        await fx.ExecuteSqlAsync(
            "ALTER TABLE dbo.AccountAuditLogs ADD CONSTRAINT CK_Test_BlockAudit CHECK (NewName <> N'BLOCK');");

        try
        {
            using var put = await PutAsync(client, account!.Id, "BLOCK", "block@example.com");
            Assert.Equal(HttpStatusCode.InternalServerError, put.StatusCode);
            Assert.Equal(("Keep", "keep@example.com"), await fx.GetAccountAsync(account.Id));
            Assert.Equal(0, await fx.CountAuditLogsAsync());
        }
        finally
        {
            await fx.ExecuteSqlAsync(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Test_BlockAudit') " +
                "ALTER TABLE dbo.AccountAuditLogs DROP CONSTRAINT CK_Test_BlockAudit;");
        }
    }

    [Fact]
    public async Task MalformedJson_Returns400_WithUnifiedErrorFormat()
    {
        await fx.ResetDataAsync();
        var client = fx.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/myofficeacpd");
        request.Headers.Add("Idempotency-Key", "bad-json-01");
        request.Content = new StringContent("{", Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorDto>(JsonOptions);
        Assert.NotNull(error);
        Assert.Equal("bad_request", error!.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        Assert.Equal(0, await fx.CountAccountsAsync());
    }

    [Fact]
    public async Task IdempotencyKey_PersistedAcrossNewClient()
    {
        await fx.ResetDataAsync();
        using (var client = fx.CreateClient())
        {
            await PostCreateAsync(client, "persist-01", "P", "p@example.com");
        }

        using var client2 = fx.CreateClient();
        using var replay = await PostCreateAsync(client2, "persist-01", "P", "p@example.com");
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(1, await fx.CountAccountsAsync());
    }

    private static async Task<HttpResponseMessage> PostCreateAsync(HttpClient client, string key, string name, string email)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/myofficeacpd");
        request.Headers.Add("Idempotency-Key", key);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new { name, email }),
            Encoding.UTF8,
            "application/json");
        return await client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string id, string name, string email) =>
        client.PutAsJsonAsync($"/api/myofficeacpd/{id}", new { name, email });

    private static async Task<List<AccountDto>> GetListAsync(HttpClient client, string? name = null, string? email = null)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(name)) query.Add($"name={Uri.EscapeDataString(name)}");
        if (!string.IsNullOrWhiteSpace(email)) query.Add($"email={Uri.EscapeDataString(email)}");
        var path = "/api/myofficeacpd" + (query.Count == 0 ? "" : "?" + string.Join("&", query));
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<AccountDto>>(JsonOptions))!;
    }

    private sealed class AccountDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    private sealed class ErrorDto
    {
        public string Message { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
    }
}