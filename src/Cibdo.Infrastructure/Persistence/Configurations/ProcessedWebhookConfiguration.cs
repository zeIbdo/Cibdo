using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cibdo.Infrastructure.Persistence.Configurations;

public sealed class ProcessedWebhookConfiguration : IEntityTypeConfiguration<ProcessedWebhook>
{
    public void Configure(EntityTypeBuilder<ProcessedWebhook> builder)
    {
        builder.ToTable("processed_webhooks");

        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).HasMaxLength(ProcessedWebhook.MaxIdLength).ValueGeneratedNever();
    }
}
