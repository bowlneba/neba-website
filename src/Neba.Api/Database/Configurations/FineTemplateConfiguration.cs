using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Contracts.Fines;
using Neba.Api.Features.Fines.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class FineTemplateConfiguration : IEntityTypeConfiguration<FineTemplate>
{
    internal const string ForeignKeyName = "fine_template_id";

    public void Configure(EntityTypeBuilder<FineTemplate> builder)
    {
        builder.ToTable("fine_templates", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint("ck_fine_templates_default_amount_positive", "default_amount > 0"));

        builder.ConfigureShadowId();
        builder.Property(template => template.Id).IsUlid();
        builder.HasAlternateKey(template => template.Id);

        // Unique ignoring case. EF cannot model an index on lower(name), so the migration adds ix_fine_templates_name_lower.
        builder.Property(template => template.Name).HasMaxLength(FineLimits.MaxNameLength).IsRequired();
        builder.Property(template => template.Description).HasMaxLength(FineLimits.MaxDescriptionLength).IsRequired();
        builder.Property(template => template.DefaultAmount).HasPrecision(6, 2).IsRequired();
        builder.Property(template => template.IsRetired).IsRequired();

        // As OilPattern.Version.
        builder.Property(template => template.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
    }
}
