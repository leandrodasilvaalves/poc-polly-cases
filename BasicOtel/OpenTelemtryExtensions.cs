using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace BasicOtel;

public static class OpenTelemtryExtensions
{
    public static void AddOtel(this WebApplicationBuilder builder, Action<OtelOptions> action)
    {
        var options = new OtelOptions();
        action.Invoke(options);

        builder.Configuration["OTEL_SERVICE_NAME"]= options.ServiceName;
        
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var otel = builder.Services.AddOpenTelemetry();

        otel.WithMetrics(metrics =>
        {
            metrics.AddAspNetCoreInstrumentation();
            metrics.AddMeter(options.ServiceName);
            metrics.AddMeter("Microsoft.AspNetCore.Hosting");
            metrics.AddMeter("Microsoft.AspNetCore.Server.Kestrel");
        });

        otel.WithTracing(tracing =>
        {
            tracing.AddAspNetCoreInstrumentation();
            tracing.AddHttpClientInstrumentation();
            tracing.AddSource(options.ServiceName);
        });

        otel.UseOtlpExporter(OtlpExportProtocol.HttpProtobuf, options.GetUri());
    }
}

public class OtelOptions(
    string serviceName = "service",
    string endpoint = "localhost",
    int port = 4318)
{
    public string ServiceName { get; set; } = serviceName;
    public string Endpoint { get; set; } = endpoint;
    public int Port { get; set; } = port;
    public Uri GetUri() => new($"{Endpoint}:{Port}");
}