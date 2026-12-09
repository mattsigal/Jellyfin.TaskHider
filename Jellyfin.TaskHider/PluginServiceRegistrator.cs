using Jellyfin.TaskHider.Filtering;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Net;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.TaskHider;

public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddTransient<IStartupFilter, TaskHiderStartupFilter>();

        // Replace Jellyfin's default ScheduledTasksWebSocketListener so WebSocket updates
        // also omit tasks hidden by Task Hider.
        var existing = serviceCollection.FirstOrDefault(d =>
            d.ServiceType == typeof(IWebSocketListener)
            && string.Equals(d.ImplementationType?.Name, "ScheduledTasksWebSocketListener", StringComparison.Ordinal));

        if (existing is not null)
        {
            serviceCollection.Remove(existing);
        }

        serviceCollection.AddSingleton<FilteredScheduledTasksWebSocketListener>();
        serviceCollection.AddSingleton<IWebSocketListener>(sp =>
            sp.GetRequiredService<FilteredScheduledTasksWebSocketListener>());
    }
}
