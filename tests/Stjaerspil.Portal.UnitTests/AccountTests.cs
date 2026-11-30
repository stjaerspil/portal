using Stjaerspil.Portal.Domain.Accounts;
using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.UnitTests;

public class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void First_profile_is_the_owner_profile()
    {
        var account = new Account(PhoneNumber.Parse("41000009"), Now);
        var own = account.AddProfile("Martin", "fox", null, false, Now);
        var child = account.AddProfile("Ida", "unicorn", 2018, true, Now);

        Assert.True(own.IsOwner);
        Assert.False(child.IsOwner);
        Assert.Same(own, account.OwnProfile);
    }

    [Theory]
    [InlineData("", "fox", null)]
    [InlineData("   ", "fox", null)]
    [InlineData("Ida", "ukendt", null)]
    [InlineData("Ida", "fox", 1800)]
    [InlineData("Ida", "fox", 2030)]
    public void Invalid_profile_is_rejected(string name, string avatar, int? year)
    {
        var account = new Account(PhoneNumber.Parse("41000009"), Now);
        Assert.Throws<ArgumentException>(() => account.AddProfile(name, avatar, year, false, Now));
    }

    [Fact]
    public void Profile_name_is_trimmed_and_length_limited()
    {
        var account = new Account(PhoneNumber.Parse("41000009"), Now);
        Assert.Equal("Ida", account.AddProfile("  Ida ", "fox", null, false, Now).FirstName);
        Assert.Throws<ArgumentException>(() => account.AddProfile(new string('a', 31), "fox", null, false, Now));
    }

    [Fact]
    public void Avatar_keys_are_unique_ascii()
    {
        Assert.Equal(Avatars.All.Count, Avatars.All.Select(a => a.Key).Distinct().Count());
        Assert.All(Avatars.All, a => Assert.Matches("^[a-z]+$", a.Key));
    }

    [Fact]
    public void Session_expires_and_can_be_revoked()
    {
        var s = new LoginSession(Guid.NewGuid(), TimeSpan.FromDays(180), "ua", Now);
        Assert.True(s.IsActive(Now.AddDays(179)));
        Assert.False(s.IsActive(Now.AddDays(180)));
        s.Revoke(Now);
        Assert.False(s.IsActive(Now));
    }
}
