using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.Infrastructure.Persistence.Configurations;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> b)
    {
        b.ToTable("accounts");
        b.HasKey(a => a.Id);
        b.Property(a => a.Id).ValueGeneratedNever();
        b.Property(a => a.Phone).HasMaxLength(16).IsRequired();
        b.HasIndex(a => a.Phone).IsUnique();
        b.Property(a => a.Role).HasConversion<string>().HasMaxLength(16);
        b.Ignore(a => a.OwnProfile);
        b.HasMany(a => a.Profiles).WithOne().HasForeignKey(p => p.AccountId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(a => a.Profiles).UsePropertyAccessMode(PropertyAccessMode.Property);
    }
}

internal sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> b)
    {
        b.ToTable("profiles");
        b.HasKey(p => p.Id);
        b.Property(p => p.Id).ValueGeneratedNever();
        b.Property(p => p.FirstName).HasMaxLength(Profile.MaxNameLength).IsRequired();
        b.Property(p => p.Avatar).HasMaxLength(32).IsRequired();
        // Eksisterende profiler er synlige, indtil den voksne slår det fra.
        b.Property(p => p.ShowcaseVisible).HasDefaultValue(true);
        b.HasIndex(p => p.AccountId);
        // Højst én egen profil pr. konto.
        b.HasIndex(p => p.AccountId, "IX_profiles_AccountId_owner").IsUnique().HasFilter("\"IsOwner\"");
    }
}
