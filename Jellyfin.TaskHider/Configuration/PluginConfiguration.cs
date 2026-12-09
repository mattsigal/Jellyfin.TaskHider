using MediaBrowser.Model.Plugins;

namespace Jellyfin.TaskHider.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    public List<string> HiddenTaskIds { get; set; } = new();
}
