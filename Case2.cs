using System.Text.Json;
using Polly;
using Polly.CircuitBreaker;

namespace PocPolly;

public static class Case2
{
    public static void Execute()
    {
        var value = 0;
        DateTime lastTime = DateTime.Now;

        var stateProvider = new CircuitBreakerStateProvider();
        var resilience = new ResiliencePipelineBuilder()
            .AddCircuitBreaker(new()
            {
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(3),
                ShouldHandle = new PredicateBuilder()
                    .Handle<ArgumentException>(),
                BreakDuration = TimeSpan.FromSeconds(10),
                StateProvider = stateProvider,
                OnOpened = args =>
                {
                    Console.WriteLine("[OnOpened] value: {0}, props: {1}", 
                        value, args.Context.Properties.ToJson());
                    return ValueTask.CompletedTask;
                },
                OnClosed = args =>
                {
                    Console.WriteLine("[OnClosed] value: {0}, props: {1}", 
                        value, args.Context.Properties.ToJson());
                    return ValueTask.CompletedTask;
                }
            })
            .AddRetry(new()
            {
                MaxRetryAttempts = 5,    
                BackoffType = DelayBackoffType.Linear,  
                Delay = TimeSpan.FromSeconds(2),          
                ShouldHandle = new PredicateBuilder()
                    .Handle<ArgumentException>()
                    .Handle<BrokenCircuitException>(),
                OnRetry = args =>
                {
                    var now = DateTime.Now;
                    if(args.AttemptNumber == 0)
                    {
                        lastTime = now;                        
                    }
                    var diff = now - lastTime;

                    Console.WriteLine("[OnRetry] value: {0}", value);

                    Console.WriteLine("[OnRetry] now: {0}, last: {1}, diff: {2}", 
                        now.ToString("HH:mm:ss"), 
                        lastTime.ToString("HH:mm:ss"), 
                        diff.Seconds);

                    Console.WriteLine("[OnRetry] duration (ms): {0}", args.Duration.TotalMilliseconds);
                    Console.WriteLine("[OnRetry] attempt: {0}", args.AttemptNumber);
                    Console.WriteLine("[OnRetry] exception: {0}", args.Outcome.Exception?.Message);
                    Console.WriteLine("[OnRetry] circuit state: {0}", stateProvider.CircuitState);

                    lastTime = now;
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
        
        
        resilience.Execute(() =>
        {
            try
            {
                MyAction(value);
            }
            finally
            {
                value++;
            }
        });
    }

    static void MyAction(int value)
    {
        Console.WriteLine($"MyAction: {value}");
        if (value < 10)
            throw new ArgumentException("Wrong value here!");

        Console.WriteLine("{0} - Hello, World!", DateTime.Now.ToString("HH:mm:ss"));
    }

    static string ToJson(this object obj) => JsonSerializer.Serialize(obj);
}