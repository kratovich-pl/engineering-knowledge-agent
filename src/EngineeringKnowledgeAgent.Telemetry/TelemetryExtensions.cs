using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace EngineeringKnowledgeAgent.Telemetry;

public static class TelemetryExtensions
{
    /// <summary>Activity sources and meters of this solution all start with this.</summary>
    public const string Sources = "EngineeringKnowledgeAgent.*";

    /// <summary>
    /// Traces and metrics of the service: its own, outgoing HTTP and SQL. They and the logs are exported over OTLP when
    /// <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> is set; the other standard <c>OTEL_*</c> settings apply too.
    /// </summary>
    public static IHostApplicationBuilder AddTelemetry(
        this IHostApplicationBuilder builder,
        string serviceName,
        Action<TracerProviderBuilder>? tracing = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var export = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(traces =>
            {
                traces.AddSource(Sources).AddHttpClientInstrumentation().AddSqlClientInstrumentation();
                tracing?.Invoke(traces);
                if (export)
                {
                    traces.AddOtlpExporter();
                }
            })
            .WithMetrics(metrics =>
            {
                // The ASP.NET Core and HttpClient meters are built into .NET.
                metrics.AddMeter(Sources, "Microsoft.AspNetCore.Hosting", "System.Net.Http")
                    .AddSqlClientInstrumentation();
                if (export)
                {
                    metrics.AddOtlpExporter();
                }
            });
        if (export)
        {
            builder.Services.AddOpenTelemetry().WithLogging(
                logs => logs.AddOtlpExporter(), options => options.IncludeFormattedMessage = true);
        }

        return builder;
    }
}
