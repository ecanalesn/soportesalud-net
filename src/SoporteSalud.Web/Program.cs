using System.Text.Json.Serialization;
using SoporteSalud.Web.Data;
using SoporteSalud.Web.Metrics;
using SoporteSalud.Web.Presentation;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Oracle")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Oracle en appsettings.json");
// .NET admite los nombres de zona IANA ("Europe/Madrid") también en Windows
var zone = TimeZoneInfo.FindSystemTimeZoneById(builder.Configuration["SoporteSalud:TimeZone"] ?? "Europe/Madrid");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(zone);
builder.Services.AddSingleton<ITicketRepository>(new OracleTicketRepository(connectionString));
builder.Services.AddSingleton(new MetricsCalculator(zone));
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddSingleton<ViewFormatter>();

builder.Services
    .AddControllersWithViews(options => options.Filters.Add<DomainExceptionFilter>())
    // Los enumerados viajan en JSON por su nombre ("EN_CURSO"), no por su número
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddCheck("oracle", new OracleHealthCheck(connectionString));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
