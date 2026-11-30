using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Content;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.Application.Abstractions;

public interface IPortalDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<Profile> Profiles { get; }
    DbSet<LoginCode> LoginCodes { get; }
    DbSet<SmsMessage> SmsMessages { get; }
    DbSet<LoginSession> LoginSessions { get; }
    DbSet<ContentItem> ContentItems { get; }

    DatabaseFacade Database { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
