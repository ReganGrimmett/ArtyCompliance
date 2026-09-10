using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.RichText;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextCollaborationPersistenceFoundationTests
{
    [Fact]
    public void Attachment_HasStableGeneratedIdentity()
    {
        var attachment =
            new OrganizationArtifactRichTextAttachment();

        Assert.NotEqual(
            Guid.Empty,
            attachment.Id);

        Assert.NotEqual(
            Guid.Empty,
            attachment.ConcurrencyToken);
    }

    [Fact]
    public void Attachment_DefaultsFailClosed()
    {
        var attachment =
            new OrganizationArtifactRichTextAttachment();

        Assert.Equal(
            OrganizationArtifactRichTextAttachmentStatuses
                .Created,
            attachment.Status);

        Assert.Equal(
            OrganizationArtifactRichTextAttachmentSecurityStates
                .Quarantined,
            attachment.SecurityState);

        Assert.False(
            attachment.SignatureVerified);
    }

    [Fact]
    public void AttachmentPart_HasIndependentStableIdentity()
    {
        var part =
            new OrganizationArtifactRichTextAttachmentPart();

        Assert.NotEqual(
            Guid.Empty,
            part.Id);
    }

    [Fact]
    public void CommentThread_DefaultsOpenWithConcurrencyIdentity()
    {
        var thread =
            new GovernedRichTextCommentThread();

        Assert.Equal(
            GovernedRichTextCommentThreadStatuses
                .Open,
            thread.Status);

        Assert.NotEqual(
            Guid.Empty,
            thread.Id);

        Assert.NotEqual(
            Guid.Empty,
            thread.ConcurrencyToken);
    }

    [Fact]
    public void Comment_HasStableAppendOnlyIdentity()
    {
        var comment =
            new GovernedRichTextComment();

        Assert.NotEqual(
            Guid.Empty,
            comment.Id);
    }

    [Fact]
    public void CommentAuditEvent_HasStableHistoricalIdentity()
    {
        var audit =
            new GovernedRichTextCommentAuditEvent();

        Assert.NotEqual(
            Guid.Empty,
            audit.Id);

        Assert.Equal(
            "{}",
            audit.MetadataJson);
    }

    [Fact]
    public void CollaborationLimits_BoundUserControlledText()
    {
        Assert.Equal(
            80,
            GovernedRichTextCollaborationLimits
                .MaximumResourceTypeLength);

        Assert.Equal(
            100,
            GovernedRichTextCollaborationLimits
                .MaximumFieldKeyLength);

        Assert.Equal(
            2000,
            GovernedRichTextCollaborationLimits
                .MaximumAnchorTextSnapshotLength);

        Assert.Equal(
            12000,
            GovernedRichTextCollaborationLimits
                .MaximumCommentBodyLength);
    }

    [Fact]
    public void AttachmentLifecycle_SeparatesReleasedFromQuarantine()
    {
        Assert.NotEqual(
            OrganizationArtifactRichTextAttachmentStatuses
                .Released,
            OrganizationArtifactRichTextAttachmentStatuses
                .Quarantined);

        Assert.NotEqual(
            OrganizationArtifactRichTextAttachmentSecurityStates
                .Released,
            OrganizationArtifactRichTextAttachmentSecurityStates
                .Quarantined);
    }
}
