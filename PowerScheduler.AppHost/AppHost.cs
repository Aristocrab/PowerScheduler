var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var database = postgres.AddDatabase("powerschedulerdb");

var webApi = builder.AddProject<Projects.PowerScheduler_WebApi>("webapi")
    .WithReference(database)
    .WaitFor(database)
    .WithUrlForEndpoint("https", url =>
    {
        url.Url = "/scalar";
        url.DisplayText = "Scalar";
    });

builder.AddViteApp("frontend", "../PowerScheduler.Web")
    .WithPnpm()
    .WithReference(webApi)
    .WaitFor(webApi);

builder.Build().Run();
