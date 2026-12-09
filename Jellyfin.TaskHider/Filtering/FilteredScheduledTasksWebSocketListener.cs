using Jellyfin.Data.Events;
using MediaBrowser.Controller.Net;
using MediaBrowser.Model.Session;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.TaskHider.Filtering;

/// <summary>
/// Replaces Jellyfin's built-in ScheduledTasksWebSocketListener so live WebSocket pushes
/// also respect Task Hider's hidden task list.
/// </summary>
public class FilteredScheduledTasksWebSocketListener
    : BasePeriodicWebSocketListener<IEnumerable<TaskInfo>, WebSocketListenerState>
{
    private readonly ITaskManager _taskManager;
    private bool _disposed;

    public FilteredScheduledTasksWebSocketListener(
        ILogger<FilteredScheduledTasksWebSocketListener> logger,
        ITaskManager taskManager)
        : base(logger)
    {
        _taskManager = taskManager;
        _taskManager.TaskExecuting += OnTaskExecuting;
        _taskManager.TaskCompleted += OnTaskCompleted;
    }

    protected override SessionMessageType Type => SessionMessageType.ScheduledTasksInfo;

    protected override SessionMessageType StartType => SessionMessageType.ScheduledTasksInfoStart;

    protected override SessionMessageType StopType => SessionMessageType.ScheduledTasksInfoStop;

    public void NotifyTasksChanged()
    {
        SendData(true);
    }

    protected override Task<IEnumerable<TaskInfo>> GetDataToSend()
    {
        var hiddenIds = Plugin.Instance?.GetHiddenTaskIdSet();

        var tasks = _taskManager.ScheduledTasks
            .OrderBy(t => t.Name)
            .Select(TaskFilterHelper.BuildTaskInfo)
            .Where(t => !t.IsHidden && (hiddenIds is null || !hiddenIds.Contains(t.Id)));

        return Task.FromResult(tasks);
    }

    protected override async ValueTask DisposeAsyncCore()
    {
        if (!_disposed)
        {
            _taskManager.TaskExecuting -= OnTaskExecuting;
            _taskManager.TaskCompleted -= OnTaskCompleted;
            _disposed = true;
        }

        await base.DisposeAsyncCore().ConfigureAwait(false);
    }

    private void OnTaskCompleted(object? sender, TaskCompletionEventArgs e)
    {
        e.Task.TaskProgress -= OnTaskProgress;
        SendData(true);
    }

    private void OnTaskExecuting(object? sender, GenericEventArgs<IScheduledTaskWorker> e)
    {
        SendData(true);
        e.Argument.TaskProgress += OnTaskProgress;
    }

    private void OnTaskProgress(object? sender, GenericEventArgs<double> e)
    {
        SendData(false);
    }
}
