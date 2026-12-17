// Local development orchestration. MySQL and Flyway are added by their own issues.
var builder = DistributedApplication.CreateBuilder(args);

// The dev client secret is generated per machine and kept by Aspire. It is never committed.
var clientSecret = builder.AddParameter(
    "oidc-client-secret",
    new GenerateParameterDefault { MinLength = 32, Special = false },
    secret: true);

// No data volume: Keycloak imports a realm only when it doesn't exist yet, so a fresh start each run
// keeps realms/backplane-realm.json the source of truth. Local development only.
var keycloak = builder.AddKeycloak("keycloak")
    .WithRealmImport("./realms")
    .WithEnvironment("BACKPLANE_CLIENT_SECRET", clientSecret);

builder.AddDotnetProject("host", "../Backplane.Host/Backplane.Host.csproj")
    .WithEnvironment("Backplane__Authentication__Oidc__Authority",
        ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}/realms/backplane"))
    .WithEnvironment("Backplane__Authentication__Oidc__ClientId", "backplane")
    .WithEnvironment("Backplane__Authentication__Oidc__ClientSecret", clientSecret)
    .WaitFor(keycloak);

await builder.Build().RunAsync();
