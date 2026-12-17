namespace MyOfficeAcpd.Models;

public class AccountAuditLog
{
    public long Id { get; set; }
    public string AccountId { get; set; } = string.Empty;
    public string OldName { get; set; } = string.Empty;
    public string NewName { get; set; } = string.Empty;
    public string OldEmail { get; set; } = string.Empty;
    public string NewEmail { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}