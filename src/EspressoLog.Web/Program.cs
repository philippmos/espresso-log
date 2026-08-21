using System.Globalization;
using Dapper;
using EspressoLog.Web.Components;
using EspressoLog.Web.Data;
using MudBlazor;
using MudBlazor.Services;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddKeyPerFile("/run/secrets", optional: true);

// Einzelnutzer-Anwendung: durchgängig deutsche Zahlen- und Datumsformate.
var culture = new CultureInfo("de-DE");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// Spaltennamen sind snake_case, Properties PascalCase.
DefaultTypeMap.MatchNamesWithUnderscores = true;
SqlMapper.AddTypeHandler(new DateOnlyTypeHandler());

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices(options =>
{
    options.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.BottomCenter;
    options.SnackbarConfiguration.VisibleStateDuration = 2500;
    options.SnackbarConfiguration.ShowTransitionDuration = 150;
    options.SnackbarConfiguration.HideTransitionDuration = 150;
    options.SnackbarConfiguration.PreventDuplicates = false;
    options.SnackbarConfiguration.NewestOnTop = true;
});

var connectionString = builder.Configuration.GetConnectionString("EspressoLog")
    ?? throw new InvalidOperationException(
        "Verbindungszeichenfolge 'ConnectionStrings:EspressoLog' fehlt.");

builder.Services.AddSingleton(serviceProvider =>
{
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
    dataSourceBuilder.UseLoggerFactory(serviceProvider.GetRequiredService<ILoggerFactory>());
    return dataSourceBuilder.Build();
});

builder.Services.AddSingleton<DatabaseInitializer>();
builder.Services.AddScoped<BeanRepository>();
builder.Services.AddScoped<BeanBatchRepository>();
builder.Services.AddScoped<ShotRepository>();

builder.Services.AddHealthChecks();

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>().InitializeAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapHealthChecks("/healthz");
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
