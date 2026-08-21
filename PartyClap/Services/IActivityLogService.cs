using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using PartyClap.Models;

namespace PartyClap.Services
{
    public interface IActivityLogService
    {
        void Log(HttpContext httpContext, string actionType, string summary, bool success = true,
            string entityType = null, string entityId = null, bool isSecurityEvent = false);

        void LogSecurity(HttpContext httpContext, string summary, bool success = false);

        List<ActivityLogEntry> GetRecent(int limit = 50, string roleFilter = null);
        List<ActivityLogEntry> GetSecurityEvents(int limit = 20);
        ActivityLogSearchResult Search(ActivityLogSearchCriteria criteria);
        ActivityLogEntry GetById(string id);
        AdminDashboardStats GetDashboardStats();
    }
}
