namespace MyOfficeAcpd.Models;

public class IdempotencyRecord
{
    public long Id { get; set; }
    public string RequestKey { get; set; } = string.Empty;
    public string RequestName { get; set; } = string.Empty;
    public string RequestEmail { get; set; } = string.Empty;
    public string AccountId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}