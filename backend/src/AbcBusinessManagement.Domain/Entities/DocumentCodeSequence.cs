namespace AbcBusinessManagement.Domain.Entities;

public class DocumentCodeSequence
{
    public string DocumentTypeCode { get; set; } = string.Empty;
    public int Year { get; set; }
    public int LastNumber { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
