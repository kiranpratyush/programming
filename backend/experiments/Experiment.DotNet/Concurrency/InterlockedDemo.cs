namespace Experiment.DotNet.Concurrency;

public static class InterlockedDemo
{
    public static void Run()
    {
        /* TaskCompletionSource:
         * 1. Want to manually handle Task setting up the value when something finishes
         * 2. Caller waits on completion of Task
         */
        int value = 0;
        Interlocked.Increment(ref value);
        Interlocked.Increment(ref value);
        Console.WriteLine(value);
    }
}
