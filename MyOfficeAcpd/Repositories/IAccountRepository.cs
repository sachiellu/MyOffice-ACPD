using MyOfficeAcpd.Models;

namespace MyOfficeAcpd.Repositories;

public interface IAccountRepository
{
    Task<MyOfficeAcpdAccount?> GetActiveByIdAsync(string id, CancellationToken ct = default);
    Task<MyOfficeAcpdAccount?> GetByIdIncludingDeletedAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<MyOfficeAcpdAccount>> ListActiveAsync(string? nameFilter, string? emailFilter, CancellationToken ct = default);
    Task<IdempotencyRecord?> GetIdempotencyByKeyAsync(string requestKey, CancellationToken ct = default);
    Task AddAccountAsync(MyOfficeAcpdAccount account, CancellationToken ct = default);
    Task AddIdempotencyAsync(IdempotencyRecord record, CancellationToken ct = default);
    Task AddAuditLogAsync(AccountAuditLog log, CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}