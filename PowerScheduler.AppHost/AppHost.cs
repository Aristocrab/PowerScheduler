var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var database = postgres.AddDatabase("powerschedulerdb");

builder.AddProject<Projects.PowerScheduler_WebApi>("webapi")
    .WithReference(database)
    .WaitFor(database)
    .WithUrlForEndpoint("https", url =>
    {
        url.Url = "/scalar";
        url.DisplayText = "Scalar";
    });

builder.Build().Run();
