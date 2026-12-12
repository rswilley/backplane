// Local development orchestration. MySQL, Flyway and Keycloak are added by their own issues.
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("host", "../Backplane.Host/Backplane.Host.csproj");

await builder.Build().RunAsync();
