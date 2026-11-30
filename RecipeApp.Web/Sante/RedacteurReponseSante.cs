using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RecipeApp.Web.Sante;

/// <summary>Écrit le rapport de santé en JSON, avec le statut de chaque contrôle.</summary>
public static class RedacteurReponseSante
{
    private static readonly JsonSerializerOptions OptionsJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static async Task EcrireAsync(HttpContext contexte, HealthReport rapport)
    {
        contexte.Response.ContentType = "application/json; charset=utf-8";

        var charge = new
        {
            status = rapport.Status.ToString(),
            checks = rapport.Entries.Select(entree => new
            {
                name = entree.Key,
                status = entree.Value.Status.ToString(),
                description = entree.Value.Description,
                durationMs = Math.Round(entree.Value.Duration.TotalMilliseconds, 1)
            })
        };

        await contexte.Response.WriteAsync(JsonSerializer.Serialize(charge, OptionsJson));
    }
}
