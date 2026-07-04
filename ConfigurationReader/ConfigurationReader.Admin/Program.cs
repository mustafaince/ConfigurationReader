using ConfigurationReaderAdmin.Data;
using ConfigurationReaderAdmin.Services;
using Npgsql;

var contentRoot = ResolveContentRoot();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = contentRoot,
    WebRootPath = Path.Combine(contentRoot, "wwwroot")
});

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var connectionString = builder.Configuration.GetConnectionString("ConfigurationDatabase")
    ?? "Host=localhost;Port=5432;Database=configurations;Username=postgres;Password=postgres";

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddScoped<ConfigurationRepository>();
builder.Services.AddSingleton<ConfigurationChangeNotifier>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Configurations}/{action=Index}/{id?}");

app.Run();

static string ResolveContentRoot()
{
    var baseDirectory = new DirectoryInfo(AppContext.BaseDirectory);

    for (var directory = baseDirectory; directory is not null; directory = directory.Parent)
    {
        var hasProjectFile = File.Exists(Path.Combine(directory.FullName, "ConfigurationReader.Admin.csproj"));
        var hasWebRoot = Directory.Exists(Path.Combine(directory.FullName, "wwwroot"));

        if (hasProjectFile && hasWebRoot)
        {
            return directory.FullName;
        }
    }

    return AppContext.BaseDirectory;
}
