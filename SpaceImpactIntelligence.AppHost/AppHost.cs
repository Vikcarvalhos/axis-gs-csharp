var builder = DistributedApplication.CreateBuilder(args);

var mysql = builder.AddMySql("mysql")
    .WithDataVolume()
    .AddDatabase("spaceimpactdb");

var apiService = builder.AddProject<Projects.SpaceImpactIntelligence_ApiService>("apiservice")
    .WithReference(mysql)
    .WaitFor(mysql);

builder.AddProject<Projects.SpaceImpactIntelligence_Web>("webfrontend")
    .WithReference(apiService)
    .WaitFor(apiService);

builder.Build().Run();
