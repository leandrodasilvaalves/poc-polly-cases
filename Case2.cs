using System.Text.Json;
using Polly;
using Polly.CircuitBreaker;

namespace PocPolly;

public static class Case2
{
    public static void Execute()
    {
        var breakDuration = TimeSpan.FromSeconds(10);
        DateTime lastTime = DateTime.Now;

        var stateProvider = new CircuitBreakerStateProvider();
        var resilience = new ResiliencePipelineBuilder()
            .AddCircuitBreaker(new()
            {
                FailureRatio = 0.05,
                SamplingDuration = TimeSpan.FromSeconds(10),
                MinimumThroughput = 3,
                ShouldHandle = new PredicateBuilder().Handle<ArgumentException>(),
                BreakDuration = breakDuration,
                StateProvider = stateProvider,
                OnOpened = args =>
                {
                    Console.WriteLine("[OnOpened] State: {0}", stateProvider.CircuitState);
                    return ValueTask.CompletedTask;
                },
                OnClosed = args =>
                {
                    Console.WriteLine("[OnClosed] State: {0}", stateProvider.CircuitState);
                    return ValueTask.CompletedTask;
                }
            })
            .AddRetry(new()
            {
                MaxRetryAttempts = 2,
                BackoffType = DelayBackoffType.Constant,
                Delay = TimeSpan.FromSeconds(2),
                ShouldHandle = new PredicateBuilder()
                    .Handle<ArgumentException>()
                    .Handle<BrokenCircuitException>(),
                OnRetry = args =>
                {
                    var now = DateTime.Now;
                    if (args.AttemptNumber == 0)
                    {
                        lastTime = now;
                    }
                    var diff = now - lastTime;

                    Console.WriteLine("[OnRetry] now: {0}, last: {1}, diff: {2}",
                        now.ToString("HH:mm:ss"),
                        lastTime.ToString("HH:mm:ss"),
                        diff.Seconds);

                    Console.WriteLine("[OnRetry] duration (ms): {0}", args.Duration.TotalMilliseconds);
                    Console.WriteLine("[OnRetry] attempt: {0}", args.AttemptNumber);
                    Console.WriteLine("[OnRetry] exception: {0}", args.Outcome.Exception?.Message);
                    Console.WriteLine("[OnRetry] circuit state: {0}", stateProvider.CircuitState);
                    Console.WriteLine("");

                    lastTime = now;
                    return ValueTask.CompletedTask;
                },               
            })
            .Build();

        for (int i = 0; i < 10; i++)
        {
            try
            {
                resilience.Execute(() => MyAction(i));
            }
            catch (BrokenCircuitException ex)
            {
                Console.WriteLine("[Closed] Error: {0}", ex.Message);
                Console.WriteLine("[Circuit] {0}", stateProvider.CircuitState);
                Console.WriteLine("");
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Erro] Type: {0}. Something bad here: {1}", 
                    ex.GetType(), ex.Message);
                Console.WriteLine("[Circuit] {0}", stateProvider.CircuitState);
                Console.WriteLine("");
            }
        }
    }

    static void MyAction(int value)
    {
        if (value % 2 > 0)
            throw new ArgumentException("Wrong value here!");

        Console.WriteLine("{0} - Value: {1}",
            DateTime.Now.ToString("HH:mm:ss"), value);
        Console.WriteLine("");
    }

    static string ToJson(this object obj) => JsonSerializer.Serialize(obj);
}