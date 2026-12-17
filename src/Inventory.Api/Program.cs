using Inventory.Api;
using Inventory.Api.Middleware;
using Inventory.Infrastructure;
using Serilog;

// Logger de arranque: captura errores que ocurran antes de leer la configuración.
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog: configuración (niveles, sinks de consola y archivo) en appsettings.json.
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddInventoryServices(builder.Configuration);
    builder.Services.AddControllers();
    builder.Services.AddApiServices(builder.Configuration);
    builder.Services.AddCorsPolicy(builder.Configuration);
    builder.Services.AddSwaggerDocs();


    var app = builder.Build();

    // Manejo global de errores: debe ir primero para capturar todo lo que sigue.
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseSerilogRequestLogging();

    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseHttpsRedirection();
    app.UseCors("Frontend");
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    // Crear/migrar base de datos y sembrar datos iniciales.
    app.UseDatabase();

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "La aplicación terminó de forma inesperada");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
