using Stjaerspil.Portal.Domain.Login;

namespace Stjaerspil.Portal.UnitTests;

public class LoginCodeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static LoginCode Create(string code = "123456") =>
        new("+4541000009", LoginPurpose.Login, code, TimeSpan.FromMinutes(5), null, Now);

    [Fact]
    public void Generated_codes_have_six_digits()
    {
        for (var i = 0; i < 200; i++)
            Assert.Matches("^[0-9]{6}$", LoginCode.Generate(6));
    }

    [Fact]
    public void Code_is_stored_only_as_hash()
    {
        var c = Create("123456");
        Assert.NotEmpty(c.CodeHash);
        Assert.DoesNotContain("123456", Convert.ToHexString(c.CodeHash));
        Assert.NotEqual(Create("123456").CodeHash, c.CodeHash); // forskelligt salt
    }

    [Fact]
    public void Correct_code_works_once()
    {
        var c = Create();
        Assert.Equal(CodeCheck.Ok, c.Check("123456", 5, Now.AddMinutes(1)));
        Assert.Equal(CodeCheck.Used, c.Check("123456", 5, Now.AddMinutes(1)));
    }

    [Fact]
    public void Spaces_in_typed_code_are_ignored() =>
        Assert.Equal(CodeCheck.Ok, Create().Check(" 123 456 ", 5, Now));

    [Fact]
    public void Code_expires_after_lifetime()
    {
        var c = Create();
        Assert.Equal(CodeCheck.Expired, c.Check("123456", 5, Now.AddMinutes(5)));
    }

    [Fact]
    public void Five_wrong_attempts_lock_the_code()
    {
        var c = Create();
        for (var i = 1; i <= 4; i++)
        {
            Assert.Equal(CodeCheck.Wrong, c.Check("000000", 5, Now));
            Assert.Equal(5 - i, c.RemainingAttempts(5));
        }
        Assert.Equal(CodeCheck.TooManyAttempts, c.Check("000000", 5, Now));
        Assert.Equal(CodeCheck.TooManyAttempts, c.Check("123456", 5, Now));
    }

    [Fact]
    public void Decoy_code_never_matches_a_typed_code()
    {
        var c = LoginCode.Decoy("+4541000009", LoginPurpose.Login, TimeSpan.FromMinutes(5), null, Now);
        for (var i = 0; i < 2000; i++)
            Assert.False(c.Matches(LoginCode.Generate(6)));
    }
}
