using SmartX.Application.Interfaces;
using SmartX.Application.Options;
using SmartX.Application.Services;
using SmartX.Infrastructure.Persistence;
using SmartX.Infrastructure.Seeding;
using SmartX.Infrastructure.Storage;
using SmartX.Api.Workers;
using Microsoft.Extensions.Options;
using SmartX.Domain.Mesh;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<AlarmThresholdOptions>(
    builder.Configuration.GetSection(AlarmThresholdOptions.SectionName));

// Singletons: this is the in-memory databas" for the simulation
// persist across requests within the app's lifetime, not be recreated per each request
builder.Services.AddSingleton<ISensorRepository, InMemorySensorRepository>();
builder.Services.AddSingleton<ITelemetryRepository, InMemoryTelemetryRepository>();
builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
builder.Services.AddSingleton<IAlarmEvaluationService, AlarmEvaluationService>();

// Singleton: the Queue and PriorityQueue must persist across requests.
builder.Services.AddSingleton<ITelemetryPipeline, TelemetryPipeline>();

// Scoped: stateless per-request services
builder.Services.AddScoped<IZoneValidationService, ZoneValidationService>();
builder.Services.AddScoped<ISensorService, SensorService>();
builder.Services.AddScoped<ITelemetryService, TelemetryService>();

// Singleton registry (shared live state) and the worker that fills it.
builder.Services.AddSingleton<ILiveDeviceRegistry, LiveDeviceRegistry>();
// Singleton: the per-device AVL trees are the long-term history and must persist.
builder.Services.AddSingleton<IHistoryStore, HistoryStore>();

// Mesh topology: the graph is built once from the hand-placed site plan and never changes.
builder.Services.Configure<MeshOptions>(builder.Configuration.GetSection(MeshOptions.SectionName));
builder.Services.AddSingleton(sp => MeshTopologySeeder.Build(sp.GetRequiredService<IOptions<MeshOptions>>().Value));

// Stateless routing over the graph and the registry's down/error sets.
builder.Services.AddSingleton<IMeshRoutingService, MeshRoutingService>();

// Singleton: which devices the demo keep-alive skips must be shared by the worker and the API.
builder.Services.AddSingleton<ISilencedDevices, SilencedDevices>();
builder.Services.AddHostedService<PipelineWorker>();

builder.Services.AddSingleton<IReadingAnalysisService, ReadingAnalysisService>();

// Singleton: the undo Stack and actuator Dictionary must persist across requests.
builder.Services.AddSingleton<ICommandService, CommandService>();

// Singleton: the transition table is the learned history and must persist.
builder.Services.AddSingleton<IPredictionEngine, PredictionEngine>();

builder.Services.AddScoped<IDeviceSearchService, DeviceSearchService>();

// Startup demo seeder: runs after PipelineWorker so the pipeline is already draining.
builder.Services.AddHostedService<DemoSeedWorker>();

builder.Services.Configure<HeartbeatOptions>(builder.Configuration.GetSection(HeartbeatOptions.SectionName));

builder.Services.AddHostedService<HeartbeatWorker>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
    policy.WithOrigins("http://localhost:5086", "https://localhost:7079", "http://localhost:8080")
          .AllowAnyHeader()
          .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("BlazorClient");
//app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Seed on startup
using (var scope = app.Services.CreateScope())
{
    var sensorRepo = scope.ServiceProvider.GetRequiredService<ISensorRepository>();
    DataSeeder.Seed(sensorRepo);
    // Seed learned history so Suggested Actions is populated from the first request.
    scope.ServiceProvider.GetRequiredService<IPredictionEngine>().SeedHistory();

    // Long-term telemetry history for the AVL tree. Runs before the hosted services start,
    // so it ends at startup time and the live readings land after it.
    if (app.Configuration.GetValue<bool>("History:BackfillEnabled", true))
    {
        int written = HistoryBackfill.Run(
            scope.ServiceProvider.GetRequiredService<IHistoryStore>(),
            scope.ServiceProvider.GetRequiredService<IAlarmEvaluationService>(),
            DateTime.UtcNow,
            app.Configuration.GetValue<int>("History:BackfillDays", 7),
            app.Configuration.GetValue<int>("History:BackfillIntervalMinutes", 1));
        app.Logger.LogInformation("History backfill wrote {Count} readings", written);
    }
}

app.Run();

//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//