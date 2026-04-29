using System.Net.Http.Json;
using System.Text.Json;
using BasicOtel;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace PocPolly;

public class Case3
{
    public static Task ExecuteAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddOtel(x =>
        {
            x.ServiceName = "PocPolly.Case3";
            x.Endpoint = "http://localhost";
            x.Port = 4328;
        });

        builder.Services.AddHttpClient<ICustomerClient, CustomerClient>(client =>
        {
            client.BaseAddress = new Uri("http://localhost:5000");
        })
        .AddPolicyHandler(RetryPolicy)
        .AddPolicyHandler(CircuitBreakPolicy);

        var app = builder.Build();

        app.MapGet("/", () => new { version = "1.0.0", app = "PocPolly.Case3" });

        app.MapGet("/customers", async ([FromQuery] string query, ICustomerClient client) =>
        {
            return Results.Ok(await client.GetAllAsync(query));
        });

        return app.RunAsync("http://localhost:6000");
    }

    private static IAsyncPolicy<HttpResponseMessage> RetryPolicy => HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, wait => TimeSpan.FromSeconds(wait * 2),
            (response, span, retry, ctx) =>
            {
                var statusCode = response.Result.StatusCode;
                var message = response.Result.ReasonPhrase;
                Console.WriteLine("Retry: {0}, StatusCode: {1}, Message: {2}", retry, statusCode, message);
                Console.WriteLine("Now: {0}, TimeStamp: {1}", DateTime.Now.ToString("T"), span);
                Console.WriteLine("");
                Console.WriteLine("");
            }
        );

    private static IAsyncPolicy<HttpResponseMessage> CircuitBreakPolicy => HttpPolicyExtensions
        .HandleTransientHttpError()
        .CircuitBreakerAsync(3, TimeSpan.FromSeconds(30),
        onBreak: (ex, span) =>
        {
            Console.WriteLine("[onBreak] - Now: {0}, TimeStamp: {1}",
                DateTime.Now.ToString("T"), span);
        },
        onHalfOpen: () =>
        {
            Console.WriteLine("[onHalfOpen] - Now: {0}",
                DateTime.Now.ToString("T"));
        },
        onReset: () =>
        {
            Console.WriteLine("[onReset] - Now: {0}",
                DateTime.Now.ToString("T"));
        });
}

public record Customer(Guid Id, string Name, string Document, DateTime RegisteredAt);
public record CustomerData(List<Customer> Data, int Count, int Page, int NextPage, int TotalPages);

public interface ICustomerClient
{
    Task<CustomerData?> GetAllAsync(string query, int delay = 0);
}

public class CustomerClient(HttpClient httpClient) : ICustomerClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<CustomerData?> GetAllAsync(string query, int delay = 0)
    {
        var response = await _httpClient
            .GetFromJsonAsync<CustomerData>($"api/v1/customers?q={query}&delay={delay}");

        Console.WriteLine("timpestamp: [{0}], data: {1}",
            DateTime.Now.ToString("s"),
            JsonSerializer.Serialize(response));

        return response;
    }
}
