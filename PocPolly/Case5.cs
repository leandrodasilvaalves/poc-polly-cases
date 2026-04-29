using BasicOtel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;

namespace PocPolly;

public class Case5
{
    public static Task ExecuteAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.AddOtel(x =>
        {
            x.ServiceName = "PocPolly.Case5";
            x.Endpoint = "http://localhost";
            x.Port = 4328;
        });

        builder.Services.AddHttpClient<ICustomerClient, CustomerClient>(client =>
       {
           client.BaseAddress = new Uri("http://localhost:5000");
       })
       .AddPolicyHandler(RetryPolicy)
       .AddPolicyHandler(CircuitBreakPolicy)
       .AddPolicyHandler(TimeoutPolicy);


        var app = builder.Build();

        app.MapGet("/customers", async ([FromQuery] string query, int delay, ICustomerClient client) =>
        {
            return Results.Ok(await client.GetAllAsync(query, delay));
        });

        return app.RunAsync("http://localhost:6000");
    }

    private static IAsyncPolicy<HttpResponseMessage> RetryPolicy => HttpPolicyExtensions
        .HandleTransientHttpError()
        .Or<TimeoutRejectedException>()
        .WaitAndRetryAsync(3, wait => TimeSpan.FromSeconds(wait * 2),
            (response, span, retry, ctx) =>
            {
                var statusCode = response?.Result?.StatusCode;
                var message = response?.Result?.ReasonPhrase;
                Console.WriteLine("Retry: {0}, StatusCode: {1}, Message: {2}", retry, statusCode, message);
                Console.WriteLine("Now: {0}, TimeStamp: {1}\n\n", DateTime.Now.ToString("T"), span);
            }
        );

    private static IAsyncPolicy<HttpResponseMessage> CircuitBreakPolicy => HttpPolicyExtensions
        .HandleTransientHttpError()
        .Or<TimeoutRejectedException>()
        .CircuitBreakerAsync(3, TimeSpan.FromSeconds(30),
        onBreak: (ex, span) =>
        {
            Console.WriteLine("[onBreak] - Now: {0}, TimeStamp: {1}\n",
                DateTime.Now.ToString("T"), span);
        },
        onHalfOpen: () =>
        {
            Console.WriteLine("[onHalfOpen] - Now: {0}\n",
                DateTime.Now.ToString("T"));
        },
        onReset: () =>
        {
            Console.WriteLine("[onReset] - Now: {0}\n",
                DateTime.Now.ToString("T"));
        });

    private static IAsyncPolicy<HttpResponseMessage> TimeoutPolicy =>
        Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(3),
        onTimeoutAsync: (context, timespan, task) =>
        {
            Console.WriteLine("[Timout] Execution timed out: {0}\n",
                timespan.TotalSeconds);

            return Task.CompletedTask;
        });
}