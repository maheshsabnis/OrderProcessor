using Microsoft.EntityFrameworkCore;
using OrderProcessor.Data;
using OrderProcessor.Services;
using TickerQ.DependencyInjection;
using TickerQ.EntityFrameworkCore.Customizer;
using TickerQ.EntityFrameworkCore.DependencyInjection;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Interfaces.Managers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddOpenApi();

// Register EF Core with SQL Server for application data (Orders)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AppDb")));

// Register order processing service
builder.Services.AddScoped<OrderProcessingService>();

// Register TickerQ with EF Core persistence using the application DbContext
builder.Services.AddTickerQ(options =>
{
    options.AddOperationalStore(efOptions =>
    {
        efOptions.UseApplicationDbContext<AppDbContext>(
            ConfigurationType.UseModelCustomizer);
    });
});

var app = builder.Build();

// Apply pending migrations on startup
using (var scope = app.Services.CreateScope())
{
    // Migrate application database
    var appDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    appDb.Database.Migrate();

    // Schedule the cron ticker for order processing (every 15 seconds via UI, every 1 min via TickerQ cron backup)
    var cronManager = scope.ServiceProvider.GetRequiredService<ICronTickerManager<CronTickerEntity>>();
    try
    {
        await cronManager.AddAsync(new CronTickerEntity
        {
            Function = "ProcessPendingOrders",
            Expression = "*/1 * * * *",
            IsEnabled = true
        });
        Console.WriteLine("TickerQ: Cron ticker 'ProcessPendingOrders' scheduled.");
    }
    catch
    {
        // Cron ticker already exists from a previous run
        Console.WriteLine("TickerQ: Cron ticker 'ProcessPendingOrders' already registered.");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// Enable TickerQ job processor
app.UseTickerQ();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Order}/{action=Index}/{id?}");
app.MapControllers();

app.Run();
