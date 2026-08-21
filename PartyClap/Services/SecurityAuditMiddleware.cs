using Microsoft.AspNetCore.Http;

namespace PartyClap.Services
{
    /// <summary>
    /// Logs denied or suspicious requests to the activity audit log.
    /// </summary>
    public class SecurityAuditMiddleware
    {
        private readonly RequestDelegate _next;

        public SecurityAuditMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IActivityLogService activityLog)
        {
            await _next(context);

            if (context.Response.StatusCode == StatusCodes.Status401Unauthorized
                || context.Response.StatusCode == StatusCodes.Status403Forbidden)
            {
                var path = context.Request.Path.Value ?? "";
                if (path.Contains("/Account/Login", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                activityLog.LogSecurity(
                    context,
                    $"HTTP {context.Response.StatusCode} on {context.Request.Method} {path}",
                    success: false);
            }
        }
    }
}
