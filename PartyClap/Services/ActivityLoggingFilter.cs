using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PartyClap.Services
{
    /// <summary>
    /// Automatically logs customer, vendor, and admin POST actions to the activity audit log.
    /// </summary>
    public class ActivityLoggingFilter : IAsyncActionFilter
    {
        private static readonly string[] MonitoredControllers = { "Customer", "Vendor", "Admin", "Account", "Message", "Review" };

        private readonly IActivityLogService _activityLog;

        public ActivityLoggingFilter(IActivityLogService activityLog)
        {
            _activityLog = activityLog;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executed = await next();

            if (executed.Exception != null && !executed.ExceptionHandled)
            {
                return;
            }

            var controller = context.RouteData.Values["controller"]?.ToString();
            if (string.IsNullOrEmpty(controller) || !MonitoredControllers.Contains(controller, StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            var method = context.HttpContext.Request.Method;
            if (!method.Equals("POST", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var action = context.RouteData.Values["action"]?.ToString() ?? "Unknown";
            var role = context.HttpContext.GetUserRole() ?? "Anonymous";
            var userName = context.HttpContext.User?.Identity?.Name ?? "Guest";
            var actionType = ResolveActionType(controller, action);
            var success = !(executed.Result is ObjectResult obj && obj.StatusCode >= 400);

            _activityLog.Log(
                context.HttpContext,
                actionType,
                $"{role} {userName}: {controller}/{action}",
                success,
                entityType: controller);
        }

        private static string ResolveActionType(string controller, string action)
        {
            var key = (controller + action).ToLowerInvariant();
            if (key.Contains("login") || key.Contains("verifyotp") || key.Contains("google")) return ActivityActionTypes.Login;
            if (key.Contains("logout")) return ActivityActionTypes.Logout;
            if (key.Contains("register")) return ActivityActionTypes.Register;
            if (key.Contains("cart") || key.Contains("addtocart")) return ActivityActionTypes.CartAdd;
            if (key.Contains("remove")) return ActivityActionTypes.CartRemove;
            if (key.Contains("payment") || key.Contains("pay") || key.Contains("checkout")) return ActivityActionTypes.Payment;
            if (key.Contains("requestservice") || key.Contains("servicerequest")) return ActivityActionTypes.ServiceRequest;
            if (key.Contains("booking")) return ActivityActionTypes.BookingUpdate;
            if (key.Contains("wallet") || key.Contains("payout")) return key.Contains("payout") ? ActivityActionTypes.Payout : ActivityActionTypes.Wallet;
            if (key.Contains("message") || key.Contains("send")) return ActivityActionTypes.Message;
            if (key.Contains("review")) return ActivityActionTypes.Review;
            if (key.Contains("service") || key.Contains("portfolio")) return ActivityActionTypes.ServiceManage;
            if (key.Contains("calendar") || key.Contains("block")) return ActivityActionTypes.Calendar;
            if (key.Contains("profile") || key.Contains("address")) return ActivityActionTypes.ProfileUpdate;
            if (key.Contains("settings") || key.Contains("pincode") || key.Contains("state") || key.Contains("import")) return ActivityActionTypes.AdminSettings;
            return ActivityActionTypes.Other;
        }
    }
}
