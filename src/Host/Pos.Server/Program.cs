using Pos.Audit;
using Pos.Audit.Contracts;
using Pos.Kernel.Ids;
using Pos.Persistence;
using Pos.Persistence.Migrations;
using Pos.Server.Configuration;
using Pos.Server.Persistence;
using Pos.Sync;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    DotEnvFile.LoadFromRepository(builder.Environment.ContentRootPath);
}

// `migrate` runs with the owner role and exits; the server itself never migrates (D165).
if (args is ["migrate", ..])
{
    try
    {
        await DatabaseMigrator.MigrateAsync(
            DatabaseSettings.OwnerConnectionString(Environment.GetEnvironmentVariable),
            DatabaseSettings.AppPassword(Environment.GetEnvironmentVariable),
            ModuleOrder.Modules,
            CancellationToken.None);

        Console.WriteLine("Migración completada.");
        return 0;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"La migración falló: {exception.Message}");
        return 1;
    }
}

builder.Services.AddPosPersistence(DatabaseSettings.AppConnectionString(Environment.GetEnvironmentVariable));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IIdGenerator, UuidV7Generator>();
builder.Services.AddAuditModule();
builder.Services.AddSyncModule();
builder.Services.AddHealthChecks();

var app = builder.Build();

// `verify-audit` checks the audit chains with the application role and exits (D173).
if (args is ["verify-audit", ..])
{
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        var verification = await scope.ServiceProvider.GetRequiredService<IAuditVerifier>()
            .VerifyAsync(CancellationToken.None);

        foreach (var broken in verification.Breaks)
        {
            Console.Error.WriteLine(
                $"Cadena rota en el nodo {broken.NodeId}, registro {broken.Seq} ({broken.EntryId}): {broken.Fault}.");
        }

        Console.WriteLine(
            $"Registros revisados: {verification.Entries}. Cadenas rotas: {verification.Breaks.Count}.");
        return verification.Breaks.Count == 0 ? 0 : 1;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"No se pudo verificar la auditoría: {exception.Message}");
        return 2;
    }
}

app.MapHealthChecks("/health");

await app.RunAsync();
return 0;
