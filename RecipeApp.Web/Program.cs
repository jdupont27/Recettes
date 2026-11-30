using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using RecipeApp.Application;
using RecipeApp.Infrastructure;
using RecipeApp.Infrastructure.Persistence;
using RecipeApp.Web.Components;
using RecipeApp.Web.Middleware;
using RecipeApp.Web.Sante;
using Serilog;

// Application entièrement en français — fixe la culture par défaut de tous les threads
// (y compris ceux des circuits Blazor Server) pour que les dates s'affichent en français
// peu importe la locale du conteneur/serveur.
var cultureParDefaut = new CultureInfo("fr-CA");
CultureInfo.DefaultThreadCurrentCulture = cultureParDefaut;
CultureInfo.DefaultThreadCurrentUICulture = cultureParDefaut;

// Configuration initiale de Serilog (bootstrap logger)
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

	builder.Services.Configure<ForwardedHeadersOptions>(options =>
	{
		options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

		// Autorise les en-têtes X-Forwarded-* du mandataire (Fly.io) en amont.
		options.KnownIPNetworks.Clear();
		options.KnownProxies.Clear();
	});

	// Serilog : lecture depuis appsettings + écriture console et fichier
	builder.Host.UseSerilog((contexte, services, config) => config
        .ReadFrom.Configuration(contexte.Configuration)
        .ReadFrom.Services(services)
        .WriteTo.Console()
        .WriteTo.File("logs/recetteapp-.log", rollingInterval: RollingInterval.Day));

    // Services Blazor Server avec composants interactifs
    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    // Rend l'état d'authentification disponible comme paramètre en cascade (statique + interactif)
    builder.Services.AddCascadingAuthenticationState();

    // Couches Application et Infrastructure
    builder.Services.AjouterCoucheApplication();
    builder.Services.AjouterCoucheInfrastructure(builder.Configuration);

    // Contrôleurs pour l'API Vision
    builder.Services.AddControllers();

    // Rate limiting — max 10 appels/minute par utilisateur sur l'API Vision
    builder.Services.AddRateLimiter(options =>
    {
        options.AddPolicy("vision", context => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anon",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

        // Rate limiting — l'extraction vidéo est plus coûteuse et plus lente : max 3 appels/5 minutes par utilisateur
        options.AddPolicy("vision-video", context => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anon",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

        options.RejectionStatusCode = 429;
    });

    // Accès au HttpContext (nécessaire pour CurrentUserService)
    builder.Services.AddHttpContextAccessor();

    // Configuration des cookies d'authentification
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/compte/connexion";
        options.LogoutPath = "/compte/deconnexion";
        options.AccessDeniedPath = "/acces-refuse";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
    });

    // Santé : contrôles courts (3 s) de la base, de S3 et de l'API Gemini, sans paquet supplémentaire
    builder.Services.AddHttpClient(VerificateurSanteGemini.NomClientHttp, client =>
    {
        client.Timeout = TimeSpan.FromSeconds(3);
    });

    builder.Services.AddHealthChecks()
        .AddCheck<VerificateurSanteBaseDeDonnees>("db", timeout: TimeSpan.FromSeconds(3))
        .AddCheck<VerificateurSanteS3>("s3", timeout: TimeSpan.FromSeconds(3))
        .AddCheck<VerificateurSanteGemini>("gemini", timeout: TimeSpan.FromSeconds(3));

    var app = builder.Build();
	app.UseForwardedHeaders();

	// Middleware global d'erreurs
	app.UseMiddleware<GestionErreurs>();

    if (app.Environment.IsDevelopment())
    {
        app.UseHttpsRedirection();
    }

    // En-têtes de sécurité HTTP
    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
        context.Response.Headers.Append("Permissions-Policy", "camera=(), microphone=(), geolocation=()");
        await next();
    });

    app.UseRateLimiter();
    app.UseStaticFiles();
    app.UseAntiforgery();

    // Ordre important : Authentication avant Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // Endpoint de santé : accessible sans authentification (sondes et vérification locale)
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = RedacteurReponseSante.EcrireAsync
    }).AllowAnonymous();

    // Liveness : 200 tant que le processus écoute, sans vérifier DB, S3 ni Gemini.
    // Utile pour les sondes Fly, afin qu'une dépendance down ne provoque pas de 502.
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false
    }).AllowAnonymous();

    // Endpoints API REST
    app.MapControllers();

    // Composants Blazor Server
    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode();

    // Écouter le port tout de suite, avant l'init de la base : sinon Fly
    // renvoie 502 tant que Kestrel n'est pas prêt, ou si EnsureCreated échoue.
    await app.StartAsync();

    try
    {
        using var scope = app.Services.CreateScope();
        var contexte = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await contexte.Database.EnsureCreatedAsync();
        await InitialiseurDonnees.InitialiserAsync(scope.ServiceProvider);
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Initialisation de la base de données échouée.");
    }

    Log.Information("Application RecetteApp démarrée.");
    await app.WaitForShutdownAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "L'application a échoué au démarrage.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
