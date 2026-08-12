namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentCustomField
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string Key { get; set; } =
        string.Empty;

    public string Label { get; set; } =
        string.Empty;

    public string ValueType { get; set; } =
        "Text";

    public string? Value { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Assessment Assessment { get; set; } =
        null!;
}