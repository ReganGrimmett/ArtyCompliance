using Arty.Api.Data.Tenant.Deployment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Arty.Api.Data.Tenant.Deployment;

public sealed class TenantDeploymentRequestConfiguration :
    IEntityTypeConfiguration<TenantDeploymentRequest>
{
    public void Configure(
        EntityTypeBuilder<TenantDeploymentRequest> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DeploymentKey)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.AccessPath)
            .HasMaxLength(200)
            .IsRequired();

        builder.HasIndex(x => x.DeploymentKey)
            .IsUnique();
    }
}

public sealed class TenantDeploymentHistoryConfiguration :
    IEntityTypeConfiguration<TenantDeploymentHistory>
{
    public void Configure(
        EntityTypeBuilder<TenantDeploymentHistory> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.AccessPath)
            .HasMaxLength(200)
            .IsRequired();
    }
}