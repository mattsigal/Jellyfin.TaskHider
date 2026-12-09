using Jellyfin.TaskHider.Filtering;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.TaskHider.Api;

[ApiController]
[Route("TaskHider")]
[Authorize(Policy = "RequiresElevation")]
public class TaskHiderController : ControllerBase
{
    private readonly ITaskManager _taskManager;
    private readonly IPluginManager _pluginManager;
    private readonly FilteredScheduledTasksWebSocketListener? _wsListener;

    public TaskHiderController(
        ITaskManager taskManager,
        IPluginManager pluginManager,
        FilteredScheduledTasksWebSocketListener? wsListener = null)
    {
        _taskManager = taskManager;
        _pluginManager = pluginManager;
        _wsListener = wsListener;
    }

    [HttpGet("Tasks")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<TaskVisibilityItem>> GetAllTasks()
    {
        var hiddenIds = Plugin.Instance?.GetHiddenTaskIdSet()
            ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var pluginAssemblies = _pluginManager.Plugins
            .Where(p => p.Instance is not null)
            .Select(p => (p.Name, p.Instance!.GetType().Assembly))
            .ToList();

        var results = new List<TaskVisibilityItem>();

        foreach (var task in _taskManager.ScheduledTasks.OrderBy(t => t.Category).ThenBy(t => t.Name))
        {
            if (task.ScheduledTask is IConfigurableScheduledTask { IsHidden: true })
            {
                continue;
            }

            var last = task.LastExecutionResult;
            double? durationMs = null;
            DateTime? lastRunUtc = null;
            string? lastStatus = null;

            if (last is not null && last.EndTimeUtc > DateTime.MinValue)
            {
                lastRunUtc = last.EndTimeUtc;
                lastStatus = last.Status.ToString();
                if (last.EndTimeUtc >= last.StartTimeUtc)
                {
                    durationMs = (last.EndTimeUtc - last.StartTimeUtc).TotalMilliseconds;
                }
            }

            results.Add(new TaskVisibilityItem
            {
                Id = task.Id,
                Source = TaskFilterHelper.ResolveTaskSource(task.ScheduledTask.GetType().Assembly, pluginAssemblies),
                Category = string.IsNullOrWhiteSpace(task.Category) ? "Uncategorized" : task.Category,
                Name = task.Name,
                Description = task.Description,
                LastRunUtc = lastRunUtc,
                DurationMs = durationMs,
                LastStatus = lastStatus,
                IsVisible = !hiddenIds.Contains(task.Id)
            });
        }

        return Ok(results);
    }

    [HttpPost("Visibility")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public ActionResult SaveVisibility([FromBody] SaveVisibilityRequest request)
    {
        var plugin = Plugin.Instance;
        if (plugin is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        plugin.Configuration.HiddenTaskIds = (request.HiddenTaskIds ?? [])
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        plugin.SaveConfiguration();
        _wsListener?.NotifyTasksChanged();

        return NoContent();
    }
}

public sealed class TaskVisibilityItem
{
    public string Id { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? LastRunUtc { get; set; }
    public double? DurationMs { get; set; }
    public string? LastStatus { get; set; }
    public bool IsVisible { get; set; } = true;
}

public sealed class SaveVisibilityRequest
{
    public List<string> HiddenTaskIds { get; set; } = new();
}
