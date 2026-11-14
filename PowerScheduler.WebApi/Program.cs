using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using PowerScheduler.Application;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Users.Services;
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
        npgsql => npgsql.UseNodaTime()));

builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();

builder.Services.Scan(scan => scan
    .FromAssemblyOf<ApplicationAssemblyMarker>()
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

builder.Services
    .AddControllers(options =>
    {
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

    var seedUsername = app.Configuration["SeedAdmin:Username"];
    var seedPassword = app.Configuration["SeedAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(seedUsername) && !string.IsNullOrWhiteSpace(seedPassword))
    {
        var usersService = scope.ServiceProvider.GetRequiredService<IUsersService>();
        if (await usersService.EnsureAdminAsync(seedUsername, seedPassword, CancellationToken.None))
        {
            app.Logger.LogInformation("Seeded initial admin user '{Username}'.", seedUsername);
        }
    }
}

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
