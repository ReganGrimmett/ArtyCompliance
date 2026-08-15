using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Documents;

public sealed class ManagedDocumentPermissionPolicyTests
{
    [Fact]
    public void ExternalAssessor_CanViewDocumentsButCannotModifyThem()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                new[]
                {
                    ArtyPermissions.Document.View,
                    ArtyPermissions.Document.Create,
                    ArtyPermissions.Document.Manage,
                    ArtyPermissions.Document.Approve,
                    ArtyPermissions.Document.Finalize
                });

        Assert.Contains(
            ArtyPermissions.Document.View,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Manage,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Finalize,
            permissions);
    }

    [Fact]
    public void ExternalConsultant_CannotApproveOrFinalizeDocuments()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                new[]
                {
                    ArtyPermissions.Document.View,
                    ArtyPermissions.Document.Create,
                    ArtyPermissions.Document.Manage,
                    ArtyPermissions.Document.Upload,
                    ArtyPermissions.Document.Export,
                    ArtyPermissions.Document.Approve,
                    ArtyPermissions.Document.Finalize
                });

        Assert.Contains(
            ArtyPermissions.Document.Manage,
            permissions);

        Assert.Contains(
            ArtyPermissions.Document.Upload,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Approve,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Finalize,
            permissions);
    }

    [Fact]
    public void ExternalReviewer_CanReviewButCannotApproveDocuments()
    {
        var permissions =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Reviewer,
                new[]
                {
                    ArtyPermissions.Document.View,
                    ArtyPermissions.Document.Review,
                    ArtyPermissions.Document.Approve
                });

        Assert.Contains(
            ArtyPermissions.Document.Review,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Approve,
            permissions);
    }
}