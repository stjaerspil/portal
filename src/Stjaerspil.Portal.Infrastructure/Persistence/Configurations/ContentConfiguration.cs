using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;

namespace Stjaerspil.Portal.Infrastructure.Persistence.Configurations;

internal sealed class ContentConfiguration : IEntityTypeConfiguration<ContentItem>
{
    public void Configure(EntityTypeBuilder<ContentItem> b)
    {
        b.ToTable("content_items");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Game).HasMaxLength(ContentItem.MaxGameLength).IsRequired();
        b.Property(c => c.Type).HasMaxLength(ContentItem.MaxTypeLength).IsRequired();
        b.Property(c => c.Title).HasMaxLength(ContentItem.MaxTitleLength).IsRequired();
        // Uigennemsigtig JSON fra spillet. Gemmes som tekst (valideret ved modtagelse), så den kommer uændret tilbage.
        b.Property(c => c.Data).HasColumnType("text").IsRequired();
        b.Property(c => c.PreviewType).HasMaxLength(32);
        b.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(c => c.ReviewNote).HasMaxLength(ContentItem.MaxNoteLength);
        b.Property(c => c.ApprovedCreatorName).HasMaxLength(Domain.Accounts.Profile.MaxNameLength);

        b.HasIndex(c => new { c.Game, c.Type, c.Status });
        b.HasIndex(c => c.ProfileId);
        b.HasIndex(c => c.AccountId);
        b.HasIndex(c => new { c.Status, c.CreatedAt });

        // Slettes profilen/kontoen, mister indholdet sin skaber (godkendt indhold bliver liggende uden navn).
        b.HasOne<Profile>().WithMany().HasForeignKey(c => c.ProfileId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<Account>().WithMany().HasForeignKey(c => c.AccountId).OnDelete(DeleteBehavior.SetNull);
    }
}
