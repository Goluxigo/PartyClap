using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PartyClap.Models;

namespace PartyClap.DAL
{
    public class ActivityLogDAL
    {
        private readonly DBHelper _dbHelper;

        private static bool _schemaEnsured;
        private static readonly object _schemaLock = new object();

        public ActivityLogDAL(DBHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public void EnsureSchema()
        {
            if (_schemaEnsured) return;
            lock (_schemaLock)
            {
                if (_schemaEnsured) return;
                try
                {
                    using (var connection = (MySqlConnection)_dbHelper.CreateConnection())
                    {
                        connection.Open();
                        using (var command = connection.CreateCommand())
                        {
                            command.CommandText = @"
                                CREATE TABLE IF NOT EXISTS ActivityLogs (
                                    Id VARCHAR(36) NOT NULL PRIMARY KEY,
                                    OccurredAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                                    ActorUserId VARCHAR(36) NULL,
                                    ActorRole VARCHAR(20) NULL,
                                    ActorName VARCHAR(255) NULL,
                                    ActionType VARCHAR(50) NOT NULL,
                                    EntityType VARCHAR(50) NULL,
                                    EntityId VARCHAR(36) NULL,
                                    Summary VARCHAR(500) NOT NULL,
                                    IpAddress VARCHAR(45) NULL,
                                    RequestPath VARCHAR(500) NULL,
                                    IsSecurityEvent TINYINT(1) NOT NULL DEFAULT 0,
                                    Success TINYINT(1) NOT NULL DEFAULT 1,
                                    INDEX idx_activity_occurred (OccurredAt DESC),
                                    INDEX idx_activity_actor (ActorUserId, ActorRole),
                                    INDEX idx_activity_type (ActionType),
                                    INDEX idx_activity_security (IsSecurityEvent, OccurredAt)
                                );";
                            command.ExecuteNonQuery();
                        }
                    }
                    _schemaEnsured = true;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error in ActivityLogDAL.EnsureSchema: {ex.Message}");
                }
            }
        }

        public void Insert(ActivityLogEntry entry)
        {
            EnsureSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_InsertActivityLog"))
                {
                    command.Parameters.AddWithValue("p_Id", entry.Id ?? Guid.NewGuid().ToString());
                    command.Parameters.AddWithValue("p_ActorUserId", (object)entry.ActorUserId ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_ActorRole", (object)entry.ActorRole ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_ActorName", (object)entry.ActorName ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_ActionType", entry.ActionType ?? "Other");
                    command.Parameters.AddWithValue("p_EntityType", (object)entry.EntityType ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_EntityId", (object)entry.EntityId ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_Summary", entry.Summary ?? "");
                    command.Parameters.AddWithValue("p_IpAddress", (object)entry.IpAddress ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_RequestPath", (object)entry.RequestPath ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_IsSecurityEvent", entry.IsSecurityEvent ? 1 : 0);
                    command.Parameters.AddWithValue("p_Success", entry.Success ? 1 : 0);
                    command.ExecuteNonQuery();
                }
            }
        }

        public List<ActivityLogEntry> GetRecent(int limit = 50, string roleFilter = null)
        {
            EnsureSchema();
            var logs = new List<ActivityLogEntry>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetRecentActivityLogs"))
                {
                    command.Parameters.AddWithValue("p_Limit", limit);
                    command.Parameters.AddWithValue("p_RoleFilter", (object)roleFilter ?? DBNull.Value);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            logs.Add(Map(reader));
                        }
                    }
                }
            }
            return logs;
        }

        public List<ActivityLogEntry> GetSecurityEvents(int limit = 20)
        {
            EnsureSchema();
            var logs = new List<ActivityLogEntry>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetSecurityActivityLogs"))
                {
                    command.Parameters.AddWithValue("p_Limit", limit);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            logs.Add(Map(reader));
                        }
                    }
                }
            }
            return logs;
        }

        public ActivityLogSearchResult Search(ActivityLogSearchCriteria criteria)
        {
            EnsureSchema();
            criteria ??= new ActivityLogSearchCriteria();
            if (criteria.Page < 1) criteria.Page = 1;
            if (criteria.PageSize < 1) criteria.PageSize = 25;
            if (criteria.PageSize > 200) criteria.PageSize = 200;

            var result = new ActivityLogSearchResult
            {
                Page = criteria.Page,
                PageSize = criteria.PageSize
            };

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_SearchActivityLogs"))
                {
                    command.Parameters.AddWithValue("p_FromDate", (object)criteria.From ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_ToDate", (object)criteria.To ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_RoleFilter", string.IsNullOrWhiteSpace(criteria.Role) ? (object)DBNull.Value : criteria.Role.Trim());
                    command.Parameters.AddWithValue("p_ActionType", string.IsNullOrWhiteSpace(criteria.ActionType) ? (object)DBNull.Value : criteria.ActionType.Trim());
                    command.Parameters.AddWithValue("p_IsSecurity", criteria.IsSecurity.HasValue ? (criteria.IsSecurity.Value ? 1 : 0) : -1);
                    command.Parameters.AddWithValue("p_Success", criteria.Success.HasValue ? (criteria.Success.Value ? 1 : 0) : -1);
                    command.Parameters.AddWithValue("p_Search", string.IsNullOrWhiteSpace(criteria.Search) ? (object)DBNull.Value : criteria.Search.Trim());
                    command.Parameters.AddWithValue("p_Offset", criteria.Offset);
                    command.Parameters.AddWithValue("p_Limit", criteria.PageSize);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (result.TotalCount == 0 && HasColumn(reader, "TotalCount"))
                            {
                                result.TotalCount = Convert.ToInt32(reader["TotalCount"]);
                            }
                            result.Items.Add(Map(reader));
                        }
                    }
                }
            }

            return result;
        }

        public ActivityLogEntry GetById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            EnsureSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetActivityLogById"))
                {
                    command.Parameters.AddWithValue("p_Id", id.Trim());
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return Map(reader);
                        }
                    }
                }
            }
            return null;
        }

        public AdminDashboardStats GetDashboardStats()
        {
            EnsureSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetAdminDashboardStats"))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new AdminDashboardStats
                            {
                                TotalCustomers = Convert.ToInt32(reader["TotalCustomers"]),
                                TotalVendors = Convert.ToInt32(reader["TotalVendors"]),
                                PendingVendors = Convert.ToInt32(reader["PendingVendors"]),
                                PendingServiceRequests = Convert.ToInt32(reader["PendingServiceRequests"]),
                                TodayCustomerActivities = Convert.ToInt32(reader["TodayCustomerActivities"]),
                                TodayVendorActivities = Convert.ToInt32(reader["TodayVendorActivities"]),
                                TodaySecurityEvents = Convert.ToInt32(reader["TodaySecurityEvents"]),
                                TotalRevenue = reader["TotalRevenue"] != DBNull.Value ? Convert.ToDecimal(reader["TotalRevenue"]) : 0m,
                                TotalBookings = Convert.ToInt32(reader["TotalBookings"])
                            };
                        }
                    }
                }
            }
            return new AdminDashboardStats();
        }

        private static bool HasColumn(IDataReader reader, string columnName)
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (string.Equals(reader.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static ActivityLogEntry Map(IDataReader reader)
        {
            return new ActivityLogEntry
            {
                Id = reader["Id"].ToString(),
                OccurredAt = Convert.ToDateTime(reader["OccurredAt"]),
                ActorUserId = reader["ActorUserId"] != DBNull.Value ? reader["ActorUserId"].ToString() : null,
                ActorRole = reader["ActorRole"] != DBNull.Value ? reader["ActorRole"].ToString() : null,
                ActorName = reader["ActorName"] != DBNull.Value ? reader["ActorName"].ToString() : null,
                ActionType = reader["ActionType"].ToString(),
                EntityType = reader["EntityType"] != DBNull.Value ? reader["EntityType"].ToString() : null,
                EntityId = reader["EntityId"] != DBNull.Value ? reader["EntityId"].ToString() : null,
                Summary = reader["Summary"].ToString(),
                IpAddress = reader["IpAddress"] != DBNull.Value ? reader["IpAddress"].ToString() : null,
                RequestPath = reader["RequestPath"] != DBNull.Value ? reader["RequestPath"].ToString() : null,
                IsSecurityEvent = Convert.ToBoolean(reader["IsSecurityEvent"]),
                Success = Convert.ToBoolean(reader["Success"])
            };
        }
    }
}
