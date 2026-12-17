using MyOfficeAcpd.DTOs;

namespace MyOfficeAcpd.Services;

public interface IAccountService
{
    Task<CreateAccountResult> CreateAsync(string idempotencyKey, AccountRequestDto request, CancellationToken ct = default);
    Task<AccountResponseDto?> GetByIdAsync(string id, CancellationToken ct = default);
    Task<AccountResponseDto?> UpdateAsync(string id, AccountRequestDto request, CancellationToken ct = default);
    Task<bool> DeleteAsync(string id, CancellationToken ct = default);
    Task<IReadOnlyList<AccountResponseDto>> ListAsync(string? name, string? email, CancellationToken ct = default);
}

public sealed record CreateAccountResult(AccountResponseDto Account, bool Created);