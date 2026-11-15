var builder = DistributedApplication.CreateBuilder(args);

// The database must survive restarts of the AppHost, so it needs both a named data volume and a password that
// does not change between runs (a random one would no longer match the data kept in the volume). The password
// below is for local development only; override it with the `Parameters:postgres-password` setting if needed.
var postgresPassword = builder.AddParameter("postgres-password", value: "powerscheduler-dev", secret: true);

var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithDataVolume("powerscheduler-postgres-data");
var database = postgres.AddDatabase("powerschedulerdb");

var webApi = builder.AddProject<Projects.PowerScheduler_WebApi>("webapi")
    .WithReference(database)
    .WaitFor(database)
    .WithUrlForEndpoint("https", url =>
    {
        url.Url = "/scalar";
        url.DisplayText = "Scalar";
    });

// The frontend always listens on the same port (5173), not on a random one chosen by the proxy, so a tunnel
// such as ngrok can point at it between runs.
builder.AddViteApp("frontend", "../PowerScheduler.Web")
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = 5173;
        endpoint.IsProxied = false;
    })
    .WithPnpm()
    .WithReference(webApi)
    .WaitFor(webApi);

builder.Build().Run();
