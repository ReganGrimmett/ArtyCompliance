namespace Arty.Contracts.Frameworks;

public sealed record
    MigrateCmmcAssessmentFrameworkRequest(
        Guid ExpectedConcurrencyToken,
        string Reason);

public sealed record
    CmmcAssessmentFrameworkMigrationResponse(
        Guid AssessmentId,
        Guid FrameworkId,
        Guid PreviousFrameworkVersionId,
        Guid CurrentFrameworkVersionId,
        int MigratedNodeCount,
        int PreservedAssessmentFrameworkNodeIdCount,
        int VersionNumber,
        Guid ConcurrencyToken,
        string SemanticFingerprint,
        bool Migrated);