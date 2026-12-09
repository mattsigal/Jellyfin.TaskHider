using System.Reflection;
using System.Text.Json.Nodes;
using MediaBrowser.Model.Tasks;

namespace Jellyfin.TaskHider.Filtering;

public static class TaskFilterHelper
{
    public static bool IsScheduledTasksListRequest(string method, string path, string? isHiddenQuery)
    {
        if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var normalizedPath = path.TrimEnd('/');
        if (!string.Equals(normalizedPath, "/ScheduledTasks", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Only filter when the caller is asking for visible tasks (isHidden=false or omitted).
        return !string.Equals(isHiddenQuery, "true", StringComparison.OrdinalIgnoreCase);
    }

    public static string FilterScheduledTasksJson(string json, IReadOnlySet<string> hiddenIds)
    {
        if (hiddenIds.Count == 0 || string.IsNullOrWhiteSpace(json))
        {
            return json;
        }

        try
        {
            var node = JsonNode.Parse(json);
            if (node is not JsonArray array)
            {
                return json;
            }

            var changed = false;
            for (var i = array.Count - 1; i >= 0; i--)
            {
                if (array[i] is JsonObject obj)
                {
                    var id = (obj["Id"] ?? obj["id"])?.GetValue<string>();
                    if (!string.IsNullOrEmpty(id) && hiddenIds.Contains(id))
                    {
                        array.RemoveAt(i);
                        changed = true;
                    }
                }
            }

            return changed ? array.ToJsonString() : json;
        }
        catch
        {
            // Fail open so malformed or unexpected payloads never break the tasks dashboard.
            return json;
        }
    }

    public static string ResolveTaskSource(
        Assembly taskAssembly,
        IEnumerable<(string Name, Assembly Assembly)> plugins)
    {
        foreach (var plugin in plugins)
        {
            if (plugin.Assembly == taskAssembly)
            {
                return plugin.Name;
            }
        }

        var asmName = taskAssembly.GetName().Name ?? string.Empty;
        if (asmName.StartsWith("Jellyfin.", StringComparison.OrdinalIgnoreCase)
            || asmName.StartsWith("Emby.", StringComparison.OrdinalIgnoreCase)
            || asmName.StartsWith("MediaBrowser.", StringComparison.OrdinalIgnoreCase))
        {
            return "Jellyfin Base";
        }

        return string.IsNullOrWhiteSpace(asmName) ? "Unknown" : asmName;
    }

    public static TaskInfo BuildTaskInfo(IScheduledTaskWorker task)
    {
        var isHidden = task.ScheduledTask is IConfigurableScheduledTask configurable && configurable.IsHidden;

        return new TaskInfo
        {
            Name = task.Name,
            State = task.State,
            CurrentProgressPercentage = task.CurrentProgress,
            Id = task.Id,
            LastExecutionResult = task.LastExecutionResult,
            Triggers = task.Triggers,
            Description = task.Description,
            Category = task.Category,
            IsHidden = isHidden,
            Key = task.ScheduledTask.Key
        };
    }
}
