using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace MyOfficeAcpd.Tests;

public sealed class SqlTestFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("MYOFFICE_ACPD_CONNECTION")
        ?? "Server=localhost;Database=Myoffice_ACPD;Trusted_Connection=True;TrustServerCertificate=True;";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        RunSqlCmd(Path.Combine(root, "sql", "init.sql"));
        await ResetDataAsync();

        Environment.SetEnvironmentVariable("MYOFFICE_ACPD_CONNECTION", ConnectionString);
        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:MyofficeAcpd", ConnectionString));
    }

    public Task ResetDataAsync()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        RunSqlCmd(Path.Combine(root, "sql", "reset-test-data.sql"));
        return Task.CompletedTask;
    }

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task<int> CountAccountsAsync()
    {
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.MyOffice_ACPD", conn);
        return (int)(await cmd.ExecuteScalarAsync() ?? 0);
    }

    public async Task<int> CountAuditLogsAsync()
    {
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.AccountAuditLogs", conn);
        return (int)(await cmd.ExecuteScalarAsync() ?? 0);
    }

    public async Task<(string Name, string Email)?> GetAccountAsync(string id)
    {
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(
            "SELECT ACPD_Cname, ACPD_Email FROM dbo.MyOffice_ACPD WHERE ACPD_SID = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return (reader.GetString(0), reader.GetString(1));
    }

    public async Task ExecuteSqlAsync(string sql)
    {
        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static void RunSqlCmd(string scriptPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "sqlcmd",
            Arguments = $"-S localhost -E -i \"{scriptPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("sqlcmd not found.");
        proc.WaitForExit();
        if (proc.ExitCode != 0)
        {
            var err = proc.StandardError.ReadToEnd();
            throw new InvalidOperationException($"sqlcmd failed for {scriptPath}: {err}");
        }
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }
}