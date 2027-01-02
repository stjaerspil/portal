using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Stjaerspil.Portal.Application.Abstractions;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Infrastructure.Persistence;

public sealed class PortalDbContext(DbContextOptions<PortalDbContext> options)
    : DbContext(options), IPortalDbContext, IDataProtectionKeyContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<LoginCode> LoginCodes => Set<LoginCode>();
    public DbSet<SmsMessage> SmsMessages => Set<SmsMessage>();
    public DbSet<LoginSession> LoginSessions => Set<LoginSession>();
    public DbSet<DeletedSession> DeletedSessions => Set<DeletedSession>();
    public DbSet<ContentItem> ContentItems => Set<ContentItem>();
    public DbSet<SavedState> SavedStates => Set<SavedState>();
    public DbSet<Showcase> Showcases => Set<Showcase>();
    public DbSet<Greeting> Greetings => Set<Greeting>();
    public DbSet<Score> Scores => Set<Score>();
    public DbSet<StarCount> StarCounts => Set<StarCount>();
    public DbSet<GameRound> GameRounds => Set<GameRound>();
    public DbSet<GameVisit> GameVisits => Set<GameVisit>();

    /// <summary>Nøgler til cookies mv., så login overlever en ny udrulning.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PortalDbContext).Assembly);
        modelBuilder.Entity<DataProtectionKey>().ToTable("data_protection_keys");
    }
}
