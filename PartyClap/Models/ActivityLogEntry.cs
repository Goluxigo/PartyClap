using System;
using System.Collections.Generic;

namespace PartyClap.Models
{
    public class ActivityLogSearchCriteria
    {
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string Role { get; set; }
        public string ActionType { get; set; }
        public bool? IsSecurity { get; set; }
        public bool? Success { get; set; }
        public string Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;

        public int Offset => Math.Max(0, (Page - 1) * PageSize);
    }

    public class ActivityLogSearchResult
    {
        public List<ActivityLogEntry> Items { get; set; } = new List<ActivityLogEntry>();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    }

    public class ActivityLogEntry
    {
        public string Id { get; set; }
        public DateTime OccurredAt { get; set; }
        public string ActorUserId { get; set; }
        public string ActorRole { get; set; }
        public string ActorName { get; set; }
        public string ActionType { get; set; }
        public string EntityType { get; set; }
        public string EntityId { get; set; }
        public string Summary { get; set; }
        public string IpAddress { get; set; }
        public string RequestPath { get; set; }
        public bool IsSecurityEvent { get; set; }
        public bool Success { get; set; }
    }

    public class AdminDashboardStats
    {
        public int TotalCustomers { get; set; }
        public int TotalVendors { get; set; }
        public int PendingVendors { get; set; }
        public int PendingServiceRequests { get; set; }
        public int TodayCustomerActivities { get; set; }
        public int TodayVendorActivities { get; set; }
        public int TodaySecurityEvents { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalBookings { get; set; }
    }
}
