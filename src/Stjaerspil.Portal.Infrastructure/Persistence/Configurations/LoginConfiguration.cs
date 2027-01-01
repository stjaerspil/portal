using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Infrastructure.Persistence.Configurations;

internal sealed class LoginCodeConfiguration : IEntityTypeConfiguration<LoginCode>
{
    public void Configure(EntityTypeBuilder<LoginCode> b)
    {
        b.ToTable("login_codes");
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Phone).HasMaxLength(16).IsRequired();
        b.Property(c => c.Purpose).HasConversion<string>().HasMaxLength(16);
        b.Property(c => c.IpAddress).HasMaxLength(64);
        b.HasIndex(c => c.CreatedAt);
    }
}

internal sealed class SmsMessageConfiguration : IEntityTypeConfiguration<SmsMessage>
{
    public void Configure(EntityTypeBuilder<SmsMessage> b)
    {
        b.ToTable("sms_messages");
        b.HasKey(m => m.Id);
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Phone).HasMaxLength(16).IsRequired();
        b.Property(m => m.Kind).HasConversion<string>().HasMaxLength(16);
        b.Property(m => m.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(m => m.Provider).HasMaxLength(32);
        b.Property(m => m.Error).HasMaxLength(500);
        b.Property(m => m.IpAddress).HasMaxLength(64);
        b.HasIndex(m => new { m.Phone, m.CreatedAt });
        b.HasIndex(m => new { m.IpAddress, m.CreatedAt });
        b.HasIndex(m => m.CreatedAt);
    }
}

internal sealed class LoginSessionConfiguration : IEntityTypeConfiguration<LoginSession>
{
    public void Configure(EntityTypeBuilder<LoginSession> b)
    {
        b.ToTable("login_sessions");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.UserAgent).HasMaxLength(200);
        b.HasIndex(s => s.AccountId);
        b.HasOne<Account>().WithMany().HasForeignKey(s => s.AccountId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DeletedSessionConfiguration : IEntityTypeConfiguration<DeletedSession>
{
    public void Configure(EntityTypeBuilder<DeletedSession> b)
    {
        b.ToTable("deleted_sessions");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
    }
}
