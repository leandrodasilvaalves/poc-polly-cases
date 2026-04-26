using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace PocPolly;

public class Case3
{
    public static void Execute()
    {
        var client = Provider.GetService<ICustomerClient>()!;
        client.GetAllAsync().Wait();
    }

    private static IServiceProvider Provider
    {
        get
        {
            var services = new ServiceCollection();
            services.AddHttpClient<ICustomerClient, CustomerClient>(client =>
            {
                client.BaseAddress = new Uri("http://localhost:5000");
            })
            .AddPolicyHandler(RetryPolicy);

            return services.BuildServiceProvider();
        }
    }

    private static IAsyncPolicy<HttpResponseMessage> RetryPolicy => HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, wait => TimeSpan.FromSeconds(wait * 2),
            (response, span, retry, ctx) =>
            {
                var statusCode = response.Result.StatusCode;
                var message = response.Result.ReasonPhrase;
                Console.WriteLine("Retry: {0}, StatusCode: {1}, Message: {2}", retry, statusCode, message);
                Console.WriteLine("Now: {0}, TimeStamp: {1}", DateTime.Now.ToString("HH:mm:ss"), span);
                Console.WriteLine("");
                Console.WriteLine("");
            }
        );
}


public record Customer(Guid Id, string Name, string Document, DateTime RegisteredAt);
public record CustomerData(List<Customer> Data, int Count, int Page, int NextPage, int TotalPages);

public interface ICustomerClient
{
    Task GetAllAsync();
}

public class CustomerClient(HttpClient httpClient) : ICustomerClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task GetAllAsync()
    {
        var response = await _httpClient
            .GetFromJsonAsync<CustomerData>("api/v1/customers?foo=bar");

        Console.WriteLine("timpestamp: [{0}], data: {1}",
            DateTime.Now.ToString("s"),
            JsonSerializer.Serialize(response));
    }
}

