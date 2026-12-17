using Microsoft.EntityFrameworkCore;
using MyOfficeAcpd.Data;
using MyOfficeAcpd.Models;

namespace MyOfficeAcpd.Repositories;

public sealed class AccountRepository(AppDbContext db) : IAccountRepository
{
    public Task<MyOfficeAcpdAccount?> GetActiveByIdAsync(string id, CancellationToken ct = default) =>
        db.MyOfficeAcpd.AsNoTracking()
            .FirstOrDefaultAsync(x => x.AcpdSid == id && !x.IsDeleted, ct);

    public Task<MyOfficeAcpdAccount?> GetByIdIncludingDeletedAsync(string id, CancellationToken ct = default) =>
        db.MyOfficeAcpd.AsNoTracking().FirstOrDefaultAsync(x => x.AcpdSid == id, ct);

    public async Task<IReadOnlyList<MyOfficeAcpdAccount>> ListActiveAsync(string? nameFilter, string? emailFilter, CancellationToken ct = default)
    {
        var query = db.MyOfficeAcpd.AsNoTracking().Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(nameFilter))
        {
            var name = nameFilter.Trim();
            query = query.Where(x => EF.Functions.Like(x.AcpdCname, $"%{name}%"));
        }

        if (!string.IsNullOrWhiteSpace(emailFilter))
        {
            var email = emailFilter.Trim();
            query = query.Where(x => EF.Functions.Like(x.AcpdEmail, $"%{email}%"));
        }

        return await query.ToListAsync(ct);
    }

    public Task<IdempotencyRecord?> GetIdempotencyByKeyAsync(string requestKey, CancellationToken ct = default) =>
        db.IdempotencyRecords.AsNoTracking().FirstOrDefaultAsync(x => x.RequestKey == requestKey, ct);

    public Task AddAccountAsync(MyOfficeAcpdAccount account, CancellationToken ct = default)
    {
        db.MyOfficeAcpd.Add(account);
        return Task.CompletedTask;
    }

    public Task AddIdempotencyAsync(IdempotencyRecord record, CancellationToken ct = default)
    {
        db.IdempotencyRecords.Add(record);
        return Task.CompletedTask;
    }

    public Task AddAuditLogAsync(AccountAuditLog log, CancellationToken ct = default)
    {
        db.AccountAuditLogs.Add(log);
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}