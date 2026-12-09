using Jellyfin.TaskHider.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.TaskHider;

public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Task Hider";

    public override Guid Id => Guid.Parse("d4f6a8b2-7c3e-4e91-a215-8f0c3b6d4e19");

    public override string Description =>
        "Hide selected vanilla and plugin scheduled tasks from the Scheduled Tasks page without disabling them.";

    public HashSet<string> GetHiddenTaskIdSet()
    {
        var ids = Configuration?.HiddenTaskIds;
        return ids is { Count: > 0 }
            ? new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return
        [
            new PluginPageInfo
            {
                Name = "taskhider",
                EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configPage.html"
            }
        ];
    }
}
