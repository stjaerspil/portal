using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;
using Stjaerspil.Portal.Domain.Play;

namespace Stjaerspil.Portal.Application.Abstractions;

public interface IPortalDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<Profile> Profiles { get; }
    DbSet<LoginCode> LoginCodes { get; }
    DbSet<SmsMessage> SmsMessages { get; }
    DbSet<LoginSession> LoginSessions { get; }
    DbSet<DeletedSession> DeletedSessions { get; }
    DbSet<ContentItem> ContentItems { get; }
    DbSet<SavedState> SavedStates { get; }
    DbSet<Showcase> Showcases { get; }
    DbSet<Greeting> Greetings { get; }
    DbSet<Score> Scores { get; }
    DbSet<StarCount> StarCounts { get; }
    DbSet<GameRound> GameRounds { get; }
    DbSet<GameVisit> GameVisits { get; }

    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
