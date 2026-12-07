using BookingService.Api.Extensions;
using BookingService.Application.Extensions;
using BookingService.Infrastructure.Extensions;
using Hangfire;
using Hangfire.SqlServer;
using Serilog;
using Shared.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog Logging Pipeline
builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

// Modular Clean Architecture & API Registrations
builder.Services.AddApiControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerDocumentation();

// Hangfire
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(
        builder.Configuration.GetConnectionString("BookingServiceConnection"),
        new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.Zero,
            UseRecommendedIsolationLevel = true,
            DisableGlobalLocks = true
        }));

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 2;   // number of background workers
    options.Queues = ["default"];
    options.SchedulePollingInterval = TimeSpan.FromSeconds(5);
});

builder.Services.AddSharedExceptionHandling();

var app = builder.Build();

// Enable Serilog HTTP Request Logging
app.UseSerilogRequestLogging();

app.UseSharedExceptionHandling();

// Enable Hangfire dashboard (admin only in prod; open in dev)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = []   // TODO: restrict in prod
});

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();