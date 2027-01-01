using System.Collections.Concurrent;

namespace AudioBookGenerator.Core.Tests;

/// <summary>Runs async work as the window does: all that the work does not send to the background runs on the thread of the caller.</summary>
internal sealed class OneThread : SynchronizationContext
{
    private readonly BlockingCollection<Action> _actions = [];

    /// <returns>The task of the work, which is complete.</returns>
    public static Task RunAsync(Func<Task> work)
    {
        SynchronizationContext? before = Current;
        var thread = new OneThread();
        SetSynchronizationContext(thread);
        try
        {
            Task task = work();
            task.ContinueWith(_ => thread._actions.CompleteAdding(), TaskScheduler.Default);
            foreach (Action action in thread._actions.GetConsumingEnumerable())
            {
                action();
            }

            return task;
        }
        finally
        {
            SetSynchronizationContext(before);
        }
    }

    public override void Post(SendOrPostCallback d, object? state) => _actions.Add(() => d(state));
}
