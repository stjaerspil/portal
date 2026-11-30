using Npgsql;
using Stjaerspil.Portal.Infrastructure.Persistence;

namespace Stjaerspil.Portal.UnitTests;

public class ConnectionStringsTests
{
    [Fact]
    public void Postgres_url_is_converted()
    {
        var cs = new NpgsqlConnectionStringBuilder(
            ConnectionStrings.ToNpgsql("postgres://postgres:p%40ss%3Aw0rd@abc123:5432/postgres"));

        Assert.Equal("abc123", cs.Host);
        Assert.Equal(5432, cs.Port);
        Assert.Equal("postgres", cs.Database);
        Assert.Equal("postgres", cs.Username);
        Assert.Equal("p@ss:w0rd", cs.Password);
    }

    [Fact]
    public void Postgresql_scheme_default_port_and_sslmode()
    {
        var cs = new NpgsqlConnectionStringBuilder(
            ConnectionStrings.ToNpgsql("postgresql://u:p@db/portal?sslmode=require"));

        Assert.Equal(5432, cs.Port);
        Assert.Equal("portal", cs.Database);
        Assert.Equal(SslMode.Require, cs.SslMode);
    }

    [Fact]
    public void Npgsql_format_is_unchanged()
    {
        const string value = "Host=db;Database=portal;Username=u;Password=p";
        Assert.Equal(value, ConnectionStrings.ToNpgsql(value));
    }
}
