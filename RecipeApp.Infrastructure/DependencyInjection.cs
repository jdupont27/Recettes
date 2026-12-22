using Amazon;
using Amazon.S3;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RecipeApp.Application.Interfaces;
using RecipeApp.Domain.Interfaces;
using RecipeApp.Infrastructure.Identity;
using RecipeApp.Infrastructure.Persistence;
using RecipeApp.Infrastructure.Repositories;
using RecipeApp.Infrastructure.Services;

namespace RecipeApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AjouterCoucheInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var chaineConnexion = ChaineConnexionPostgres.Normaliser(
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Chaîne de connexion 'DefaultConnection' manquante."));

        // Factory pour Blazor Server — chaque opération crée son propre DbContext
        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseNpgsql(chaineConnexion,
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null)));

        // Contexte scoped pour ASP.NET Identity (SignInManager, UserManager)
        services.AddScoped<AppDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

        // ASP.NET Identity
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequiredLength = 12;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.SignIn.RequireConfirmedEmail = false;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddClaimsPrincipalFactory<ThemeClaimsPrincipalFactory>()
        .AddDefaultTokenProviders();

        // Repositories de lecture — contexte frais par méthode (thread-safe Blazor Server)
        services.AddScoped<IRecetteRepository, RecetteQueryRepository>();
        services.AddScoped<ICategorieRepository, CategorieRepository>();
        services.AddScoped<IEtiquetteRepository, EtiquetteRepository>();

        // Unité de travail — contexte frais par commande (écriture atomique)
        services.AddTransient<IUnitesDeTravail, UnitesDeTravail>();

        // Services applicatifs
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        var bucketName = configuration["AWS:BucketName"];
        if (!string.IsNullOrEmpty(bucketName))
        {
            var serviceUrl = configuration["AWS:ServiceUrl"];
            if (string.IsNullOrWhiteSpace(serviceUrl))
            {
                // Amazon S3 (comportement par défaut)
                var region = configuration["AWS:Region"] ?? "us-east-1";
                services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(RegionEndpoint.GetBySystemName(region)));
            }
            else
            {
                // Service compatible S3 (ex. Cloudflare R2) : mêmes identifiants
                // AWS_ACCESS_KEY_ID / AWS_SECRET_ACCESS_KEY, autre adresse d'API.
                services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(new AmazonS3Config { ServiceURL = serviceUrl }));
            }
            services.AddScoped<IServiceFichiers, ServiceFichiersS3>();
        }
        else
        {
            services.AddScoped<IServiceFichiers, ServiceFichiers>();
        }

        services.AddHttpClient<IServiceCourriel, ServiceCourrielResend>();

        services.AddScoped<IServiceUtilisateurs, ServiceUtilisateurs>();

        services.AddHttpClient<IServiceVision, ServiceVision>();

        // Génération d'une image de recette : compte généralement 10 à 30 s
        services.AddHttpClient<IServiceGenerationImage, ServiceGenerationImage>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(2);
        });

        // Estimation de la valeur nutritive (même clé et même modèle Gemini)
        services.AddHttpClient<IServiceNutrition, ServiceNutritionGemini>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60);
        });

        // Timeout étendu : upload de la vidéo + attente du traitement (état ACTIVE) + génération peuvent prendre plusieurs minutes
        services.AddHttpClient<IServiceVisionVideo, ServiceVisionVideo>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(5);
        });

        return services;
    }
}
