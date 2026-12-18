using System.Collections.Concurrent;

namespace ed_min_launcher_gui.Tests;

/// <summary>
/// Runs async test code on one thread with a synchronization context, the way the GUI runs a launch on its UI thread
/// (v0.11, <see cref="LaunchCoordinator"/>): every continuation of the body comes back to that thread, so the coordinator's
/// state is never touched from two threads at once. Work posted after the body has finished is dropped.
/// </summary>
internal static class UiThread
{
    public static Task Run(Func<Task> body)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            using var context = new QueueContext();
            SynchronizationContext.SetSynchronizationContext(context);
            Task task;
            try
            {
                task = body();
            }
            catch (Exception ex)
            {
                done.SetException(ex);
                return;
            }

            task.ContinueWith(_ => context.Complete(), TaskScheduler.Default);
            context.RunUntilComplete();
            if (task.IsFaulted)
            {
                done.SetException(task.Exception!.InnerExceptions);
            }
            else if (task.IsCanceled)
            {
                done.SetCanceled();
            }
            else
            {
                done.SetResult();
            }
        })
        {
            IsBackground = true,
            Name = "test UI thread",
        };
        thread.Start();
        return done.Task;
    }

    private sealed class QueueContext : SynchronizationContext, IDisposable
    {
        private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> queue = [];

        public override void Post(SendOrPostCallback d, object? state)
        {
            try
            {
                this.queue.Add((d, state));
            }
            catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
            {
                // The body has finished: dropped.
            }
        }

        public override void Send(SendOrPostCallback d, object? state) => throw new NotSupportedException();

        public override SynchronizationContext CreateCopy() => this;

        public void Complete() => this.queue.CompleteAdding();

        public void RunUntilComplete()
        {
            foreach ((SendOrPostCallback callback, object? state) in this.queue.GetConsumingEnumerable())
            {
                callback(state);
            }
        }

        public void Dispose() => this.queue.Dispose();
    }
}
