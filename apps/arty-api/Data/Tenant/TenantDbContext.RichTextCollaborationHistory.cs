using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void
        EnforceOrganizationArtifactRichTextAttachmentInvariants()
    {
        if (
            ChangeTracker
                .Entries<
                    OrganizationArtifactRichTextAttachment>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Governed rich-text attachment records cannot be deleted.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<
                    OrganizationArtifactRichTextAttachment>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(
                        x => x.OrganizationId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtifactId)
                    .IsModified ||
                entry.Property(
                        x => x.OperationId)
                    .IsModified ||
                entry.Property(
                        x => x.OriginalFileName)
                    .IsModified ||
                entry.Property(
                        x => x.NormalizedExtension)
                    .IsModified ||
                entry.Property(
                        x => x.ContentType)
                    .IsModified ||
                entry.Property(
                        x => x.ExpectedBytes)
                    .IsModified ||
                entry.Property(
                        x => x.ExpectedSha256)
                    .IsModified ||
                entry.Property(
                        x => x.PartSizeBytes)
                    .IsModified ||
                entry.Property(
                        x => x.PartCount)
                    .IsModified ||
                entry.Property(
                        x => x.StorageObjectKey)
                    .IsModified ||
                entry.Property(
                        x => x.CreatedByUserId)
                    .IsModified ||
                entry.Property(
                        x => x.ActorOrganizationId)
                    .IsModified ||
                entry.Property(
                        x => x.AccessPath)
                    .IsModified ||
                entry.Property(
                        x => x.Designation)
                    .IsModified ||
                entry.Property(
                        x => x.AccessGrantId)
                    .IsModified ||
                entry.Property(
                        x => x.CreatedAtUtc)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Governed rich-text attachment ownership and integrity identity is immutable.");
            }
        }

        if (
            ChangeTracker
                .Entries<
                    OrganizationArtifactRichTextAttachmentPart>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Completed governed rich-text attachment part receipts are immutable.");
        }
    }

    private void
        EnforceGovernedRichTextCollaborationInvariants()
    {
        if (
            ChangeTracker
                .Entries<
                    GovernedRichTextCommentThread>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Governed rich-text comment threads cannot be deleted.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<
                    GovernedRichTextCommentThread>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(
                        x => x.OrganizationId)
                    .IsModified ||
                entry.Property(
                        x => x.ResourceType)
                    .IsModified ||
                entry.Property(
                        x => x.ResourceId)
                    .IsModified ||
                entry.Property(
                        x => x.AssessmentId)
                    .IsModified ||
                entry.Property(
                        x => x.FieldKey)
                    .IsModified ||
                entry.Property(
                        x => x.CreatedByUserId)
                    .IsModified ||
                entry.Property(
                        x => x.ActorOrganizationId)
                    .IsModified ||
                entry.Property(
                        x => x.AccessPath)
                    .IsModified ||
                entry.Property(
                        x => x.Designation)
                    .IsModified ||
                entry.Property(
                        x => x.AccessGrantId)
                    .IsModified ||
                entry.Property(
                        x => x.CreatedAtUtc)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Governed rich-text comment thread resource and actor identity is immutable.");
            }
        }

        if (
            ChangeTracker
                .Entries<
                    GovernedRichTextComment>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Governed rich-text comments are append-only.");
        }

        if (
            ChangeTracker
                .Entries<
                    GovernedRichTextCommentAuditEvent>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Governed rich-text comment audit events are immutable.");
        }
    }
}
