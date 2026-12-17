namespace MyOfficeAcpd.Models;

public class MyOfficeAcpdAccount
{
    public string AcpdSid { get; set; } = string.Empty;
    public string AcpdCname { get; set; } = string.Empty;
    public string AcpdEmail { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}