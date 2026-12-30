using Microsoft.AspNetCore.Http;
using Stjaerspil.Portal.Web.Api;

namespace Stjaerspil.Portal.UnitTests;

/// <summary>En tom X-Stjaer-Spiller. Kestrel sender den videre, men testserveren i integrationstestene smider den væk, så den prøves her.</summary>
public class StatedPlayerTests
{
    private static async Task<(object? Result, bool Continued)> RunAsync(string? value)
    {
        var http = new DefaultHttpContext();
        if (value is not null) http.Request.Headers[StatedPlayer.Header] = value;
        var continued = false;
        var result = await StatedPlayer.FilterAsync(EndpointFilterInvocationContext.Create(http), _ =>
        {
            continued = true;
            return ValueTask.FromResult<object?>("svar");
        });
        return (result, continued);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_header_is_refused(string value)
    {
        var (result, continued) = await RunAsync(value);
        Assert.False(continued);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task Without_the_header_nothing_is_checked()
    {
        var (result, continued) = await RunAsync(null);
        Assert.True(continued);
        Assert.Equal("svar", result);
    }
}
