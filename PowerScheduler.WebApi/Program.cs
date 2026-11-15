using Microsoft.AspNetCore.DataProtection;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using PowerScheduler.Application;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Calculations;
using PowerScheduler.Application.Features.Chat.Interfaces;
using PowerScheduler.Application.Features.Chat.Services;
using PowerScheduler.Application.Features.Calculations.Interfaces;
using PowerScheduler.Application.Features.Factors;
using PowerScheduler.Application.Features.Factors.Interfaces;
using PowerScheduler.Application.Features.Factors.Services;
using PowerScheduler.Application.Features.Settings;
using PowerScheduler.Application.Features.Settings.Interfaces;
using PowerScheduler.Application.Features.Settings.Services;
using PowerScheduler.Application.Features.Plugins;
using PowerScheduler.Application.Features.Plugins.Services;
using PowerScheduler.Application.Features.Regions.Services;
using PowerScheduler.Application.Features.Users.Services;
using PowerScheduler.WebApi.Controllers;
using PowerScheduler.WebApi.Infrastructure;
using PowerScheduler.WebApi.Infrastructure.Auth;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog(
    (context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext(),
    writeToProviders: true);

builder.AddServiceDefaults();

builder.Services.AddSingleton<IClock>(SystemClock.Instance);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("powerschedulerdb"),
        npgsql =>
        {
            npgsql.UseNodaTime();
            npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        }));

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.Configure<WeatherOptions>(builder.Configuration.GetSection(WeatherOptions.SectionName));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<OpenMeteoWeatherProvider>();
builder.Services.AddTransient<IWeatherProvider>(services => new CachingWeatherProvider(
    services.GetRequiredService<OpenMeteoWeatherProvider>(),
    services.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>()));

// JSON answers shrink a lot; the chat stream (text/event-stream) is left out because compression would buffer it.
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["application/json", "application/problem+json"];
});

// What plugins get as FactorContext.Http: public addresses only, 10 s per request, 1 MB per response.
builder.Services.AddHttpClient(PluginHttp.ClientName, client =>
    {
        client.Timeout = PluginHttp.RequestTimeout;
        client.MaxResponseContentBufferSize = PluginHttp.MaxResponseBytes;
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PowerScheduler-Plugin/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(PluginHttp.CreateHandler);
var keysFolder = Path.GetFullPath(
    builder.Configuration["DataProtection:KeysFolder"] ?? "keys",
    builder.Environment.ContentRootPath);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysFolder));
builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
builder.Services.AddSingleton<IChatClientFactory, OpenAiChatClientFactory>();
builder.Services.AddScoped<ChatToolsFactory>();

// The chat costs money per message: anonymous visitors get a small quota per address, signed-in users a larger one.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(ChatController.RateLimitPolicy, context =>
    {
        var signedIn = context.User.Identity?.IsAuthenticated == true;
        var key = signedIn
            ? $"user:{context.User.Identity?.Name}"
            : $"ip:{context.Connection.RemoteIpAddress}";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = signedIn ? 30 : 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Services.AddBuiltInFactors();
builder.Services.AddBuiltInSolvers();

var pluginsFolder = Path.GetFullPath(
    builder.Configuration["Plugins:Folder"] ?? "plugins",
    builder.Environment.ContentRootPath);
builder.Services.AddOptions<PluginOptions>()
    .Bind(builder.Configuration.GetSection(PluginOptions.SectionName))
    .Configure(options => options.Folder = pluginsFolder);
builder.Services.AddPlugins(pluginsFolder);

builder.Services.AddSingleton<ICalculationQueue, ChannelCalculationQueue>();
builder.Services.AddHostedService<CalculationWorker>();
builder.Services.AddHostedService<DailyGenerationWorker>();

builder.Services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();

builder.Services.Scan(scan => scan
    .FromAssemblyOf<ApplicationAssemblyMarker>()
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

builder.Services
    .AddControllers(options =>
    {
        options.SuppressAsyncSuffixInActionNames = false;
        options.Filters.Add<FluentValidationActionFilter>();
        options.ModelBinderProviders.Insert(0, new NodaTimeModelBinderProvider());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var pluginsService = scope.ServiceProvider.GetRequiredService<IPluginsService>();
    await pluginsService.EnsureBuiltInPluginsAsync(CancellationToken.None);
    var loadedPlugins = await pluginsService.SyncLoadedPluginsAsync(CancellationToken.None);
    app.Logger.LogInformation("Loaded {Count} plugin(s) from '{Folder}'", loadedPlugins, pluginsFolder);

    await scope.ServiceProvider.GetRequiredService<ISettingsService>().EnsureExistsAsync(CancellationToken.None);

    var addedRegions = await scope.ServiceProvider.GetRequiredService<IRegionsService>().EnsureDefaultRegionsAsync(CancellationToken.None);
    if (addedRegions > 0)
    {
        app.Logger.LogInformation("Added {Count} default region(s)", addedRegions);
    }

    // Development convenience: regions without queues get demo queues and a capacity (Seed:DemoData).
    if (app.Configuration.GetValue<bool>("Seed:DemoData"))
    {
        var seededRegions = await scope.ServiceProvider.GetRequiredService<IDemoDataService>()
            .EnsureDemoDataAsync(CancellationToken.None);
        if (seededRegions > 0)
        {
            app.Logger.LogInformation("Seeded demo queues and capacity for {Count} region(s)", seededRegions);
        }
    }

    var factorsService = scope.ServiceProvider.GetRequiredService<IFactorsService>();
    var addedFactors = await factorsService.SyncRegisteredFactorsAsync(CancellationToken.None);
    if (addedFactors > 0)
    {
        app.Logger.LogInformation("Registered {Count} new factor(s) with default weights", addedFactors);
    }

    var seedUsername = app.Configuration["SeedAdmin:Username"];
    var seedPassword = app.Configuration["SeedAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(seedUsername) && !string.IsNullOrWhiteSpace(seedPassword))
    {
        var usersService = scope.ServiceProvider.GetRequiredService<IUsersService>();
        if (await usersService.EnsureAdminAsync(seedUsername, seedPassword, CancellationToken.None))
        {
            app.Logger.LogInformation("Seeded initial admin user '{Username}'", seedUsername);
        }
    }
}

app.UseExceptionHandler();
app.UseResponseCompression();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
