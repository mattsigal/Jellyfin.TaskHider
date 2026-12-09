using System.Text;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.TaskHider.Filtering;

public class TaskHiderMiddleware
{
    private readonly RequestDelegate _next;

    public TaskHiderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var isHiddenParam = context.Request.Query["isHidden"].FirstOrDefault();
        if (!TaskFilterHelper.IsScheduledTasksListRequest(
                context.Request.Method,
                context.Request.Path.Value ?? string.Empty,
                isHiddenParam))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var hiddenIds = Plugin.Instance?.GetHiddenTaskIdSet();
        if (hiddenIds is null || hiddenIds.Count == 0)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        // Prevent inner compression so we can safely read and filter the JSON payload.
        context.Request.Headers.Remove("Accept-Encoding");

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context).ConfigureAwait(false);

            buffer.Position = 0;
            if (context.Response.StatusCode == StatusCodes.Status200OK
                && context.Response.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true
                && string.IsNullOrEmpty(context.Response.Headers.ContentEncoding))
            {
                using var reader = new StreamReader(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                var bodyText = await reader.ReadToEndAsync().ConfigureAwait(false);
                var filtered = TaskFilterHelper.FilterScheduledTasksJson(bodyText, hiddenIds);
                var bytes = Encoding.UTF8.GetBytes(filtered);

                context.Response.ContentLength = bytes.Length;
                context.Response.Body = originalBody;
                await originalBody.WriteAsync(bytes).ConfigureAwait(false);
                return;
            }

            context.Response.Body = originalBody;
            await buffer.CopyToAsync(originalBody).ConfigureAwait(false);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }
}
