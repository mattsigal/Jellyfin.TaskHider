using Jellyfin.TaskHider.Filtering;
using Xunit;

namespace Jellyfin.TaskHider.Tests;

public class TaskFilterHelperTests
{
    [Theory]
    [InlineData("GET", "/ScheduledTasks", null, true)]
    [InlineData("GET", "/ScheduledTasks", "false", true)]
    [InlineData("GET", "/ScheduledTasks/", "false", true)]
    [InlineData("GET", "/scheduledtasks", "FALSE", true)]
    [InlineData("GET", "/ScheduledTasks", "true", false)]
    [InlineData("POST", "/ScheduledTasks", null, false)]
    [InlineData("GET", "/ScheduledTasks/abc-123", null, false)]
    [InlineData("GET", "/TaskHider/Tasks", null, false)]
    public void IsScheduledTasksListRequest_MatchesOnlyVisibleListEndpoint(
        string method,
        string path,
        string? isHiddenQuery,
        bool expected)
    {
        var actual = TaskFilterHelper.IsScheduledTasksListRequest(method, path, isHiddenQuery);
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void FilterScheduledTasksJson_RemovesHiddenTaskIdsCaseInsensitively()
    {
        const string input = """
            [
              {"Id":"aaa-111","Name":"Scan Media Library"},
              {"Id":"bbb-222","Name":"Generate Chapter Markers"},
              {"Id":"ccc-333","Name":"Refresh People"}
            ]
            """;

        var hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "BBB-222" };

        var filtered = TaskFilterHelper.FilterScheduledTasksJson(input, hidden);

        Assert.Contains("aaa-111", filtered);
        Assert.DoesNotContain("bbb-222", filtered);
        Assert.Contains("ccc-333", filtered);
    }

    [Fact]
    public void FilterScheduledTasksJson_InvalidJsonFailsOpen()
    {
        const string malformed = "not-valid-json";
        var hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "aaa-111" };

        var result = TaskFilterHelper.FilterScheduledTasksJson(malformed, hidden);

        Assert.Equal(malformed, result);
    }

    [Fact]
    public void ResolveTaskSource_MatchesPluginAssemblyAndFallsBackToJellyfinBase()
    {
        var thisAsm = typeof(TaskFilterHelperTests).Assembly;
        var coreAsm = typeof(MediaBrowser.Model.Tasks.TaskInfo).Assembly;

        var pluginSource = TaskFilterHelper.ResolveTaskSource(thisAsm, [("Intro Skipper", thisAsm)]);
        var baseSource = TaskFilterHelper.ResolveTaskSource(coreAsm, [("Intro Skipper", thisAsm)]);

        Assert.Equal("Intro Skipper", pluginSource);
        Assert.Equal("Jellyfin Base", baseSource);
    }
}
