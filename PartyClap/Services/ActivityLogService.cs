using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using PartyClap.DAL;
using PartyClap.Models;

namespace PartyClap.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly ActivityLogDAL _activityLogDAL;

        public ActivityLogService(ActivityLogDAL activityLogDAL)
        {
            _activityLogDAL = activityLogDAL;
        }

        public void Log(HttpContext httpContext, string actionType, string summary, bool success = true,
            string entityType = null, string entityId = null, bool isSecurityEvent = false)
        {
            if (httpContext == null || string.IsNullOrWhiteSpace(summary)) return;

            try
            {
                var entry = new ActivityLogEntry
                {
                    Id = Guid.NewGuid().ToString(),
                    OccurredAt = DateTime.Now,
                    ActorUserId = httpContext.GetUserId(),
                    ActorRole = httpContext.GetUserRole(),
                    ActorName = httpContext.User?.Identity?.Name ?? httpContext.Session.GetString("UserName"),
                    ActionType = actionType ?? ActivityActionTypes.Other,
                    EntityType = entityType,
                    EntityId = entityId,
                    Summary = Truncate(summary, 500),
                    IpAddress = GetClientIp(httpContext),
                    RequestPath = httpContext.Request.Path.Value,
                    IsSecurityEvent = isSecurityEvent,
                    Success = success
                };
                _activityLogDAL.Insert(entry);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ActivityLogService.Log failed: {ex.Message}");
            }
        }

        public void LogSecurity(HttpContext httpContext, string summary, bool success = false)
        {
            Log(httpContext, ActivityActionTypes.SecurityDenied, summary, success, isSecurityEvent: true);
        }

        public List<ActivityLogEntry> GetRecent(int limit = 50, string roleFilter = null)
            => _activityLogDAL.GetRecent(limit, roleFilter);

        public List<ActivityLogEntry> GetSecurityEvents(int limit = 20)
            => _activityLogDAL.GetSecurityEvents(limit);

        public ActivityLogSearchResult Search(ActivityLogSearchCriteria criteria)
            => _activityLogDAL.Search(criteria);

        public ActivityLogEntry GetById(string id)
            => _activityLogDAL.GetById(id);

        public AdminDashboardStats GetDashboardStats()
            => _activityLogDAL.GetDashboardStats();

        private static string GetClientIp(HttpContext context)
        {
            var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                return forwarded.Split(',')[0].Trim();
            }
            return context.Connection.RemoteIpAddress?.ToString();
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return value ?? "";
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
