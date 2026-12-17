using Microsoft.EntityFrameworkCore;
using MyOfficeAcpd.Data;
using MyOfficeAcpd.DTOs;
using MyOfficeAcpd.Exceptions;
using MyOfficeAcpd.Models;
using MyOfficeAcpd.Repositories;
using MyOfficeAcpd.Validation;

namespace MyOfficeAcpd.Services;

public sealed class AccountService(
    AppDbContext db,
    IAccountRepository repository,
    IAccountIdGenerator idGenerator) : IAccountService
{
    public async Task<CreateAccountResult> CreateAsync(string idempotencyKey, AccountRequestDto request, CancellationToken ct = default)
    {
        if (!AccountInputValidator.TryNormalizeAccountFields(request.Name, request.Email, out var name, out var email, out _))
            throw new ValidationApiException("Request body is invalid.");

        var existingKey = await repository.GetIdempotencyByKeyAsync(idempotencyKey, ct);
        if (existingKey is not null)
            return await HandleExistingIdempotencyAsync(existingKey, name, email, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var account = new MyOfficeAcpdAccount
            {
                AcpdSid = await GenerateUniqueIdAsync(ct),
                AcpdCname = name,
                AcpdEmail = email,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await repository.AddAccountAsync(account, ct);
            await repository.AddIdempotencyAsync(new IdempotencyRecord
            {
                RequestKey = idempotencyKey,
                RequestName = name,
                RequestEmail = email,
                AccountId = account.AcpdSid,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await repository.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new CreateAccountResult(ToDto(account), Created: true);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            var record = await repository.GetIdempotencyByKeyAsync(idempotencyKey, ct);
            if (record is null)
                throw;

            return await HandleExistingIdempotencyAsync(record, name, email, ct);
        }
    }

    private async Task<CreateAccountResult> HandleExistingIdempotencyAsync(
        IdempotencyRecord record,
        string name,
        string email,
        CancellationToken ct)
    {
        if (!AccountInputValidator.ContentEquivalent(record.RequestName, record.RequestEmail, name, email))
            throw new ConflictApiException("Idempotency-Key was already used with different content.");

        var account = await repository.GetByIdIncludingDeletedAsync(record.AccountId, ct);
        if (account is null || account.IsDeleted)
            throw new ConflictApiException("Account for this Idempotency-Key is not available.");

        return new CreateAccountResult(ToDto(account), Created: false);
    }

    public async Task<AccountResponseDto?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var account = await repository.GetActiveByIdAsync(id, ct);
        return account is null ? null : ToDto(account);
    }

    public async Task<AccountResponseDto?> UpdateAsync(string id, AccountRequestDto request, CancellationToken ct = default)
    {
        if (!AccountInputValidator.TryNormalizeAccountFields(request.Name, request.Email, out var name, out var email, out _))
            throw new ValidationApiException("Request body is invalid.");

        var account = await db.MyOfficeAcpd.FirstOrDefaultAsync(x => x.AcpdSid == id && !x.IsDeleted, ct);
        if (account is null)
            return null;

        if (account.AcpdCname == name && account.AcpdEmail == email)
            return ToDto(account);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var audit = new AccountAuditLog
            {
                AccountId = account.AcpdSid,
                OldName = account.AcpdCname,
                NewName = name,
                OldEmail = account.AcpdEmail,
                NewEmail = email,
                ChangedAt = DateTime.UtcNow
            };

            account.AcpdCname = name;
            account.AcpdEmail = email;
            account.UpdatedAt = DateTime.UtcNow;

            await repository.AddAuditLogAsync(audit, ct);
            await repository.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return ToDto(account);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct = default)
    {
        var account = await db.MyOfficeAcpd.FirstOrDefaultAsync(x => x.AcpdSid == id && !x.IsDeleted, ct);
        if (account is null)
            return false;

        account.IsDeleted = true;
        account.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<AccountResponseDto>> ListAsync(string? name, string? email, CancellationToken ct = default)
    {
        var items = await repository.ListActiveAsync(name, email, ct);
        return items.Select(ToDto).ToList();
    }

    private async Task<string> GenerateUniqueIdAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var id = idGenerator.Generate();
            if (!await db.MyOfficeAcpd.AnyAsync(x => x.AcpdSid == id, ct))
                return id;
        }

        throw new InvalidOperationException("Unable to generate unique account id.");
    }

    private static AccountResponseDto ToDto(MyOfficeAcpdAccount account) =>
        new()
        {
            Id = account.AcpdSid,
            Name = account.AcpdCname,
            Email = account.AcpdEmail
        };
}