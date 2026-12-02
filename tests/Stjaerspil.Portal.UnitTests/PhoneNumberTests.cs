using Stjaerspil.Portal.Domain.Accounts;

namespace Stjaerspil.Portal.UnitTests;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("41000009")]
    [InlineData("41 00 00 09")]
    [InlineData("+45 41 00 00 09")]
    [InlineData("+4541000009")]
    [InlineData("004541000009")]
    [InlineData("4541000009")]
    [InlineData(" 41-00-00-09 ")]
    public void Danish_numbers_are_normalized(string input)
    {
        Assert.True(PhoneNumber.TryParse(input, out var phone));
        Assert.Equal("+4541000009", phone.Value);
        Assert.Equal("4541000009", phone.Msisdn);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("02345678")]
    [InlineData("12345678")]
    [InlineData("+46 41000009")]
    [InlineData("+1 4100000912")]
    [InlineData("2028525a")]
    [InlineData("41000009; DROP")]
    public void Invalid_or_foreign_numbers_are_rejected(string? input) =>
        Assert.False(PhoneNumber.TryParse(input, out _));

    [Fact]
    public void Masked_hides_all_but_last_two_digits()
    {
        var phone = PhoneNumber.Parse("41000009");
        Assert.Equal("+45 ******09", phone.Masked);
        Assert.Equal(phone.Masked, phone.ToString());
        Assert.DoesNotContain("2028", phone.ToString());
    }
}
