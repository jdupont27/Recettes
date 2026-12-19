using Npgsql;
using RecipeApp.Infrastructure.Persistence;

namespace RecipeApp.Tests.Persistence;

public class ChaineConnexionPostgresTests
{
    [Fact]
    public void Uri_Aiven_AppliquePetitPoolParDefaut()
    {
        var resultat = new NpgsqlConnectionStringBuilder(ChaineConnexionPostgres.Normaliser(
            "postgres://avnadmin:mdp@hote.aivencloud.com:12345/defaultdb?sslmode=require"));

        Assert.Equal("hote.aivencloud.com", resultat.Host);
        Assert.Equal(12345, resultat.Port);
        Assert.Equal(SslMode.Require, resultat.SslMode);
        Assert.Equal(ChaineConnexionPostgres.TaillePoolMaxParDefaut, resultat.MaxPoolSize);
        Assert.Equal(ChaineConnexionPostgres.DureeVieInactiveParDefaut, resultat.ConnectionIdleLifetime);
    }

    [Fact]
    public void ChaineCleValeur_AppliquePetitPoolParDefaut()
    {
        var resultat = new NpgsqlConnectionStringBuilder(ChaineConnexionPostgres.Normaliser(
            "Host=db;Port=5432;Database=RecipeApp;Username=recipeapp;Password=x"));

        Assert.Equal("db", resultat.Host);
        Assert.Equal(ChaineConnexionPostgres.TaillePoolMaxParDefaut, resultat.MaxPoolSize);
    }

    [Fact]
    public void ChaineCleValeur_RespecteTaillePoolExplicite()
    {
        var resultat = new NpgsqlConnectionStringBuilder(ChaineConnexionPostgres.Normaliser(
            "Host=db;Database=RecipeApp;Username=u;Password=x;Maximum Pool Size=12;Connection Idle Lifetime=30"));

        Assert.Equal(12, resultat.MaxPoolSize);
        Assert.Equal(30, resultat.ConnectionIdleLifetime);
    }
}
