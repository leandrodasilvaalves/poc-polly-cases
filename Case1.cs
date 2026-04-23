using Polly;

namespace PocPolly;

public static class Case1
{
    public static void Execute()
    {
        var value = 0;

        var retry = Policy
            .Handle<ArgumentException>()
            .WaitAndRetry(20,
                wait => TimeSpan.FromSeconds(wait * 2),
                (ex, span, retry, ctx) =>
                {
                    Console.WriteLine("Retry: {0}, Ex: {1}, Cor: {2}",
                        retry, ex.Message, ctx.CorrelationId);
                    Console.WriteLine("Now: {0}, TimeStamp: {1}, Value: {2}",
                        DateTime.Now.ToString("HH:mm:ss"), span, value);
                }
            );

        var breaker = Policy
            .Handle<ArgumentException>()
            .CircuitBreaker(5, TimeSpan.FromSeconds(10),
            onBreak: (ex, span) =>
            {
                Console.WriteLine("[onBreak] - Now: {0}, TimeStamp: {1}, Value: {2}",
                    DateTime.Now.ToString("HH:mm:ss"), span, value);
            },
            onHalfOpen: () =>
            {
                Console.WriteLine("[onHalfOpen] - Now: {0}, Value: {1}",
                    DateTime.Now.ToString("HH:mm:ss"), value);
            },
            onReset: () =>
            {
                Console.WriteLine("[onReset] - Now: {0}, Value: {1}",
                    DateTime.Now.ToString("HH:mm:ss"), value);
            });

        var resilience = Policy.Wrap(retry, breaker);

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
        if (value < 3)
            throw new ArgumentException("Wrong value here!");

        Console.WriteLine("{0} - Hello, World!", DateTime.Now.ToString("HH:mm:ss"));
    }
}
