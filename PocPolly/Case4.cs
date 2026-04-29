using Polly;
using Polly.Timeout;

namespace PocPolly;

public static class Case4
{
    public static async Task ExecuteAsync()
    {
        DateTime lastTime = DateTime.Now;
        var options = new TimeoutStrategyOptions
        {
            Timeout = TimeSpan.FromSeconds(2),
            OnTimeout = static args =>
            {
                Console.WriteLine("[Timout] Execution timed out: {0}\n", 
                    DateTime.Now.ToString("HH:mm:ss"));

                return ValueTask.CompletedTask;
            },
            Name = "Timeout Policy"
        };

        var pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new()
            {
                MaxRetryAttempts = 3,
                ShouldHandle = new PredicateBuilder()
                    .Handle<TimeoutRejectedException>(),
                OnRetry = args =>
                {
                    var now = DateTime.Now;
                    if (args.AttemptNumber == 0)
                    {
                        lastTime = now;
                    }
                    var diff = now - lastTime;

                    Console.WriteLine("[OnRetry] now: {0}, last: {1}, diff: {2}\n",
                        now.ToString("HH:mm:ss"),
                        lastTime.ToString("HH:mm:ss"),
                        diff.Seconds);

                    lastTime = now;
                    return ValueTask.CompletedTask;
                },
            })
            .AddTimeout(options)
            .Build();

        await pipeline.ExecuteAsync(static async token =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), token);
        });
    }
}
