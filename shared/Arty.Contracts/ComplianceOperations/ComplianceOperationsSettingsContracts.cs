using System.Text.Json;

namespace Arty.Contracts.ComplianceOperations;

public sealed record ComplianceOperationsSettingsSectionResponse(
    string SectionKey,
    string DisplayName,
    int SchemaVersion,
    bool IsDefault,
    int Version,
    Guid? ConcurrencyToken,
    JsonElement Configuration,
    DateTime? UpdatedAtUtc,
    Guid? UpdatedByUserId);

public sealed record ComplianceOperationsSettingsBundleResponse(
    string TargetKind,
    Guid TargetId,
    IReadOnlyList<ComplianceOperationsSettingsSectionResponse> Sections);

public sealed record UpdateComplianceOperationsSettingsSectionRequest(
    Guid? ExpectedConcurrencyToken,
    JsonElement Configuration);