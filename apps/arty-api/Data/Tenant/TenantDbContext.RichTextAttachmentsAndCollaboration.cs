using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<
        OrganizationArtifactRichTextAttachment>
        OrganizationArtifactRichTextAttachments =>
            Set<
                OrganizationArtifactRichTextAttachment>();

    public DbSet<
        OrganizationArtifactRichTextAttachmentPart>
        OrganizationArtifactRichTextAttachmentParts =>
            Set<
                OrganizationArtifactRichTextAttachmentPart>();

    public DbSet<
        GovernedRichTextCommentThread>
        GovernedRichTextCommentThreads =>
            Set<
                GovernedRichTextCommentThread>();

    public DbSet<
        GovernedRichTextComment>
        GovernedRichTextComments =>
            Set<
                GovernedRichTextComment>();

    public DbSet<
        GovernedRichTextCommentAuditEvent>
        GovernedRichTextCommentAuditEvents =>
            Set<
                GovernedRichTextCommentAuditEvent>();
}
