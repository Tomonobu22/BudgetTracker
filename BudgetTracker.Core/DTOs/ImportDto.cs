using BudgetTracker.Core.Enums;

namespace BudgetTracker.Core.DTOs
{
    public class ImportDto
    {
        public int Id { get; set; }
        public string StoredFileName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public ImportStatus Status { get; set; }
        public DateTime UploadedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public RecordType ImportType { get; set; }
    }
}