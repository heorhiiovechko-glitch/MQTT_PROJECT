using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WindOps.MqttService.Ingestion;
using WindOps.MqttService.Ingestion.Mqtt;
using WindOps.MqttService.Ingestion.Pipeline;

var builder = Host.CreateApplicationBuilder(args);

// When launched by the Windows Service Control Manager this hosts the worker as a Windows
// Service (sets the content root to the exe folder and routes logs to the Event Log). When run
// from a console it detects it is not a service and behaves as a normal console app — so the
// single published .exe works both ways with no separate build.
builder.Services.AddWindowsService(options => options.ServiceName = "WindOps MQTT Ingestion");

// Registers the pipeline plus (in this order) the license gate and, when Postgres is the
// backend, the schema initializer and retention job — all before the processing workers.
builder.Services.AddWindOpsIngestion(builder.Configuration);

// Workers first so the queue is being drained before the broker connection opens.
builder.Services.AddHostedService<IngestionWorker>();
builder.Services.AddHostedService<MqttIngestionService>();

// Runs as a console app in development and, once installed via publish/Service/install-service.ps1,
// as a Windows Service (see docs/INSTALLATION_GUIDE.docx). The same single-file .exe covers both.
var host = builder.Build();
await host.RunAsync();
