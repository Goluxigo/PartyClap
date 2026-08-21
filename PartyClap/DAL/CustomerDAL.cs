using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using PartyClap.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PartyClap.Services;

namespace PartyClap.DAL
{
    public class CustomerDAL
    {
        private readonly DBHelper _dbHelper;
        private readonly IMemoryCache _cache;
        private readonly ILogger<CustomerDAL> _logger;
        private const string LocationsCacheKey = "CustomerDAL_Locations";

        public CustomerDAL(DBHelper dbHelper, IMemoryCache cache, ILogger<CustomerDAL> logger)
        {
            _dbHelper = dbHelper;
            _cache = cache;
            _logger = logger;
        }

        public List<ServiceListing> SearchServices(string searchTerm, string pinCode, decimal? minPrice, decimal? maxPrice, int? minRating, DateTime? eventDate, string category = null)
        {
            var services = new List<ServiceListing>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_SearchServices"))
                {
                    command.Parameters.AddWithValue("p_SearchTerm", string.IsNullOrEmpty(searchTerm) ? (object)DBNull.Value : searchTerm);
                    command.Parameters.AddWithValue("p_PinCode", string.IsNullOrEmpty(pinCode) ? (object)DBNull.Value : pinCode);
                    command.Parameters.AddWithValue("p_MinPrice", minPrice ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_MaxPrice", maxPrice ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_Category", ExploreFilterHelper.NormalizeCategory(category));
                    command.Parameters.AddWithValue("p_EventDate", eventDate.HasValue ? eventDate.Value.Date : (object)DBNull.Value);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            services.Add(new ServiceListing
                            {
                                Id = reader["Id"].ToString(),
                                VendorId = reader["VendorId"].ToString(),
                                ServiceType = reader["ServiceType"].ToString(),
                                Description = reader["Description"].ToString(),
                                Cost = Convert.ToDecimal(reader["Cost"]),
                                Unit = reader["Unit"].ToString(),
                                MediaUrl = reader["MediaUrl"] != DBNull.Value ? reader["MediaUrl"].ToString() : null,
                                Attributes = reader["Attributes"] != DBNull.Value ? reader["Attributes"].ToString() : null,
                                VendorName = reader["VendorName"].ToString(),
                                PinCode = reader["PinCode"] != DBNull.Value ? reader["PinCode"].ToString() : null,
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : null
                            });
                        }
                    }
                }
            }
            return ServiceDedupHelper.Deduplicate(services);
        }
        
        public void CreateServiceRequest(ServiceRequest request)
        {
            try 
            {
                using (var connection = _dbHelper.CreateConnection())
                {
                    connection.Open();
                    using (var command = DalSpCommand.Create(connection, "sp_CreateServiceRequest"))
                    {
                        command.Parameters.AddWithValue("p_Id", request.Id);
                        command.Parameters.AddWithValue("p_CustomerId", request.CustomerId);
                        command.Parameters.AddWithValue("p_VendorId", request.VendorId);
                        command.Parameters.AddWithValue("p_ServiceId", request.ServiceId);
                        command.Parameters.AddWithValue("p_EventDate", request.EventDate);
                        command.Parameters.AddWithValue("p_EventEndDate", request.EventEndDate ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("p_EventStartTime", string.IsNullOrWhiteSpace(request.EventStartTime) ? (object)DBNull.Value : request.EventStartTime);
                        command.Parameters.AddWithValue("p_EventEndTime", string.IsNullOrWhiteSpace(request.EventEndTime) ? (object)DBNull.Value : request.EventEndTime);
                        command.Parameters.AddWithValue("p_DayCount", request.DayCount);
                        command.Parameters.AddWithValue("p_TotalCost", request.TotalCost);
                        command.Parameters.AddWithValue("p_EventType", request.EventType);
                        command.Parameters.AddWithValue("p_GuestCount", request.GuestCount);
                        command.Parameters.AddWithValue("p_AdditionalDetails", (object)request.AdditionalDetails ?? DBNull.Value);
                        command.Parameters.AddWithValue("p_PartyLocation", string.IsNullOrWhiteSpace(request.PartyLocation) ? (object)DBNull.Value : request.PartyLocation.Trim());
                        command.Parameters.AddWithValue("p_PartyPinCode", string.IsNullOrWhiteSpace(request.PartyPinCode) ? (object)DBNull.Value : request.PartyPinCode.Trim());
                        command.Parameters.AddWithValue("p_PartyLatitude", request.PartyLatitude ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("p_PartyLongitude", request.PartyLongitude ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("p_Status", request.Status);
                        command.Parameters.AddWithValue("p_CreatedDate", request.CreatedDate);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating service request {RequestId}", request?.Id);
                throw;
            }
        }
        
        public List<ServiceRequest> GetVendorServiceRequests(string vendorId)
        {
            var requests = new List<ServiceRequest>();
            try
            {
                using (var connection = _dbHelper.CreateConnection())
                {
                    connection.Open();
                    using (var command = DalSpCommand.Create(connection, "sp_GetVendorServiceRequests"))
                    {
                        command.Parameters.AddWithValue("p_VendorId", vendorId);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                requests.Add(new ServiceRequest
                                {
                                    Id = reader["Id"].ToString(),
                                    CustomerId = reader["CustomerId"].ToString(),
                                    VendorId = reader["VendorId"].ToString(),
                                    ServiceId = reader["ServiceId"].ToString(),
                                    EventDate = Convert.ToDateTime(reader["EventDate"]),
                                    EventEndDate = reader["EventEndDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EventEndDate"]) : null,
                                    EventStartTime = reader["EventStartTime"] != DBNull.Value ? FormatBookingTime(reader["EventStartTime"]) : null,
                                    EventEndTime = reader["EventEndTime"] != DBNull.Value ? FormatBookingTime(reader["EventEndTime"]) : null,
                                    DayCount = reader["DayCount"] != DBNull.Value ? Convert.ToInt32(reader["DayCount"]) : 1,
                                    TotalCost = reader["TotalCost"] != DBNull.Value ? Convert.ToDecimal(reader["TotalCost"]) : 0m,
                                    EventType = reader["EventType"]?.ToString() ?? "",
                                    GuestCount = Convert.ToInt32(reader["GuestCount"]),
                                    AdditionalDetails = reader["AdditionalDetails"]?.ToString(),
                                    PartyLocation = TryGetString(reader, "PartyLocation"),
                                    PartyPinCode = TryGetString(reader, "PartyPinCode"),
                                    PartyLatitude = TryGetDecimal(reader, "PartyLatitude"),
                                    PartyLongitude = TryGetDecimal(reader, "PartyLongitude"),
                                    Status = reader["Status"].ToString(),
                                    CreatedDate = Convert.ToDateTime(reader["CreatedDate"]),
                                    ResponseDate = reader["ResponseDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["ResponseDate"]) : null
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading service requests for vendor {VendorId}", vendorId);
            }
            return requests;
        }
        
        public List<Dictionary<string, object>> GetCustomerServiceRequestsWithDetails(string customerId)
        {
            var requests = new List<Dictionary<string, object>>();
            try
            {
                using (var connection = _dbHelper.CreateConnection())
                {
                    connection.Open();
                    using (var command = DalSpCommand.Create(connection, "sp_GetCustomerServiceRequestsWithDetails"))
                    {
                        command.Parameters.AddWithValue("p_CustomerId", customerId);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var requestDict = new Dictionary<string, object>
                                {
                                    ["Id"] = reader["Id"].ToString(),
                                    ["CustomerId"] = reader["CustomerId"].ToString(),
                                    ["VendorId"] = reader["VendorId"].ToString(),
                                    ["ServiceId"] = reader["ServiceId"].ToString(),
                                    ["EventDate"] = Convert.ToDateTime(reader["EventDate"]),
                                    ["EventEndDate"] = reader["EventEndDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EventEndDate"]) : null,
                                    ["EventStartTime"] = reader["EventStartTime"] != DBNull.Value ? FormatBookingTime(reader["EventStartTime"]) : null,
                                    ["EventEndTime"] = reader["EventEndTime"] != DBNull.Value ? FormatBookingTime(reader["EventEndTime"]) : null,
                                    ["DayCount"] = reader["DayCount"] != DBNull.Value ? Convert.ToInt32(reader["DayCount"]) : 1,
                                    ["EventType"] = reader["EventType"]?.ToString() ?? "",
                                    ["GuestCount"] = Convert.ToInt32(reader["GuestCount"]),
                                    ["AdditionalDetails"] = reader["AdditionalDetails"]?.ToString() ?? "",
                                    ["PartyLocation"] = TryGetString(reader, "PartyLocation"),
                                    ["PartyPinCode"] = TryGetString(reader, "PartyPinCode"),
                                    ["PartyLatitude"] = TryGetDecimal(reader, "PartyLatitude"),
                                    ["PartyLongitude"] = TryGetDecimal(reader, "PartyLongitude"),
                                    ["Status"] = reader["Status"].ToString(),
                                    ["CreatedDate"] = Convert.ToDateTime(reader["CreatedDate"]),
                                    ["ResponseDate"] = reader["ResponseDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["ResponseDate"]) : null,
                                    ["VendorName"] = reader["VendorName"]?.ToString() ?? "Unknown Vendor",
                                    ["VendorEmail"] = reader["VendorEmail"]?.ToString() ?? "",
                                    ["VendorPhone"] = reader["VendorPhone"]?.ToString() ?? "",
                                    ["ServiceType"] = reader["ServiceType"]?.ToString() ?? "",
                                    ["ServiceCost"] = reader["ServiceCost"] != DBNull.Value ? Convert.ToDecimal(reader["ServiceCost"]) : 0m,
                                    ["TotalCost"] = reader["TotalCost"] != DBNull.Value ? Convert.ToDecimal(reader["TotalCost"]) : 0m
                                };
                                requests.Add(requestDict);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading service requests for customer {CustomerId}", customerId);
            }
            return requests;
        }
        
        public List<Dictionary<string, object>> GetVendorServiceRequestsWithDetails(string vendorId)
        {
            var requests = new List<Dictionary<string, object>>();
            // Removing try-catch to expose errors
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorServiceRequestsWithDetails"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var requestDict = new Dictionary<string, object>
                            {
                                ["Id"] = reader["Id"].ToString(),
                                ["CustomerId"] = reader["CustomerId"].ToString(),
                                ["VendorId"] = reader["VendorId"].ToString(),
                                ["ServiceId"] = reader["ServiceId"].ToString(),
                                ["EventDate"] = Convert.ToDateTime(reader["EventDate"]),
                                ["EventEndDate"] = reader["EventEndDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EventEndDate"]) : null,
                                ["EventStartTime"] = reader["EventStartTime"] != DBNull.Value ? FormatBookingTime(reader["EventStartTime"]) : null,
                                ["EventEndTime"] = reader["EventEndTime"] != DBNull.Value ? FormatBookingTime(reader["EventEndTime"]) : null,
                                ["DayCount"] = reader["DayCount"] != DBNull.Value ? Convert.ToInt32(reader["DayCount"]) : 1,
                                ["EventType"] = reader["EventType"]?.ToString() ?? "",
                                ["GuestCount"] = Convert.ToInt32(reader["GuestCount"]),
                                ["AdditionalDetails"] = reader["AdditionalDetails"]?.ToString() ?? "",
                                ["PartyLocation"] = TryGetString(reader, "PartyLocation"),
                                ["PartyPinCode"] = TryGetString(reader, "PartyPinCode"),
                                ["PartyLatitude"] = TryGetDecimal(reader, "PartyLatitude"),
                                ["PartyLongitude"] = TryGetDecimal(reader, "PartyLongitude"),
                                ["Status"] = reader["Status"].ToString(),
                                ["CreatedDate"] = Convert.ToDateTime(reader["CreatedDate"]),
                                ["ResponseDate"] = reader["ResponseDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["ResponseDate"]) : null,
                                ["CustomerName"] = reader["CustomerName"]?.ToString() ?? "Unknown Customer",
                                ["CustomerEmail"] = reader["CustomerEmail"]?.ToString() ?? "",
                                ["CustomerPhone"] = reader["CustomerPhone"]?.ToString() ?? "",
                                ["ServiceType"] = reader["ServiceType"]?.ToString() ?? "",
                                ["ServiceCost"] = reader["ServiceCost"] != DBNull.Value ? Convert.ToDecimal(reader["ServiceCost"]) : 0m,
                                ["TotalCost"] = reader["TotalCost"] != DBNull.Value ? Convert.ToDecimal(reader["TotalCost"]) : 0m
                            };
                            requests.Add(requestDict);
                        }
                    }
                }
            }
            return requests;
        }
        
        public void UpdateServiceRequestStatus(string requestId, string status)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateServiceRequestStatus"))
                {
                    command.Parameters.AddWithValue("p_Status", status);
                    command.Parameters.AddWithValue("p_Id", requestId);
                    command.ExecuteNonQuery();
                }
            }
        }
        
        public List<Booking> GetCustomerBookings(string customerId)
        {
            var bookings = new List<Booking>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerBookings"))
                {
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var booking = new Booking
                            {
                                Id = reader["Id"].ToString(),
                                CustomerId = reader["CustomerId"].ToString(),
                                VendorId = reader["VendorId"].ToString(),
                                ServiceId = reader["ServiceId"].ToString(),
                                BookingDate = Convert.ToDateTime(reader["BookingDate"]),
                                EventDate = Convert.ToDateTime(reader["EventDate"]),
                                EventEndDate = reader["EventEndDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EventEndDate"]) : null,
                                EventStartTime = reader["EventStartTime"] != DBNull.Value ? FormatBookingTime(reader["EventStartTime"]) : null,
                                EventEndTime = reader["EventEndTime"] != DBNull.Value ? FormatBookingTime(reader["EventEndTime"]) : null,
                                VendorCost = Convert.ToDecimal(reader["VendorCost"]),
                                CustomerTotalCost = Convert.ToDecimal(reader["CustomerTotalCost"]),
                                AdvancePaid = Convert.ToDecimal(reader["AdvancePaid"]),
                                BalanceAmount = Convert.ToDecimal(reader["BalanceAmount"]),
                                Status = reader["Status"].ToString(),
                                BalancePaidOnApp = Convert.ToBoolean(reader["BalancePaidOnApp"])
                            };
                            ApplyRefundFields(reader, booking);
                            ApplyLocationChangeFields(reader, booking);
                            if (HasColumn(reader, "PartyLocation"))
                            {
                                booking.PartyLocation = reader["PartyLocation"] != DBNull.Value ? reader["PartyLocation"].ToString() : null;
                                booking.PartyPinCode = reader["PartyPinCode"] != DBNull.Value ? reader["PartyPinCode"].ToString() : null;
                                booking.PartyLatitude = reader["PartyLatitude"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["PartyLatitude"]) : null;
                                booking.PartyLongitude = reader["PartyLongitude"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["PartyLongitude"]) : null;
                            }
                            bookings.Add(booking);
                        }
                    }
                }
            }
            return bookings;
        }

        private static void ApplyRefundFields(System.Data.Common.DbDataReader reader, Booking booking)
        {
            if (booking == null || !HasColumn(reader, "CancelledBy")) return;
            booking.CancelledBy = reader["CancelledBy"] != DBNull.Value ? reader["CancelledBy"].ToString() : null;
            booking.CancelledAt = reader["CancelledAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["CancelledAt"]) : null;
            booking.TotalPaidAtCancel = reader["TotalPaidAtCancel"] != DBNull.Value ? Convert.ToDecimal(reader["TotalPaidAtCancel"]) : 0m;
            booking.PolicyRefundPercent = reader["PolicyRefundPercent"] != DBNull.Value ? Convert.ToDecimal(reader["PolicyRefundPercent"]) : 0m;
            booking.RefundAmount = reader["RefundAmount"] != DBNull.Value ? Convert.ToDecimal(reader["RefundAmount"]) : 0m;
            booking.AdminRefundAmount = reader["AdminRefundAmount"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["AdminRefundAmount"]) : null;
            booking.RefundStatus = reader["RefundStatus"] != DBNull.Value ? reader["RefundStatus"].ToString() : null;
            booking.RefundProcessedAt = reader["RefundProcessedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["RefundProcessedAt"]) : null;
            booking.RefundProcessedBy = reader["RefundProcessedBy"] != DBNull.Value ? reader["RefundProcessedBy"].ToString() : null;
            booking.CancelReason = reader["CancelReason"] != DBNull.Value ? reader["CancelReason"].ToString() : null;
        }

        private static void ApplyLocationChangeFields(System.Data.Common.DbDataReader reader, Booking booking)
        {
            if (booking == null || !HasColumn(reader, "PendingPartyLocation")) return;
            booking.PendingPartyLocation = reader["PendingPartyLocation"] != DBNull.Value ? reader["PendingPartyLocation"].ToString() : null;
            booking.PendingPartyPinCode = reader["PendingPartyPinCode"] != DBNull.Value ? reader["PendingPartyPinCode"].ToString() : null;
            booking.PendingPartyLatitude = reader["PendingPartyLatitude"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["PendingPartyLatitude"]) : null;
            booking.PendingPartyLongitude = reader["PendingPartyLongitude"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["PendingPartyLongitude"]) : null;
            booking.LocationChangeStatus = reader["LocationChangeStatus"] != DBNull.Value ? reader["LocationChangeStatus"].ToString() : null;
            booking.LocationChangeRequestedAt = reader["LocationChangeRequestedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["LocationChangeRequestedAt"]) : null;
            booking.LocationChangeResolvedAt = reader["LocationChangeResolvedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["LocationChangeResolvedAt"]) : null;
        }

        private static bool HasColumn(System.Data.Common.DbDataReader reader, string columnName)
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void RegisterCustomer(Customer customer)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_RegisterCustomer"))
                {
                    command.Parameters.AddWithValue("p_Id", customer.Id);
                    command.Parameters.AddWithValue("p_Name", customer.Name);
                    command.Parameters.AddWithValue("p_Email", customer.Email);
                    command.Parameters.AddWithValue("p_Phone", customer.Phone);
                    command.Parameters.AddWithValue("p_PasswordHash", customer.Password);
                    command.Parameters.AddWithValue("p_WalletBalance", customer.WalletBalance);
                    command.ExecuteNonQuery();
                }
            }
        }

        public Customer GetCustomerByEmail(string email)
        {
            Customer customer = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerByEmail"))
                {
                    command.Parameters.AddWithValue("p_Email", email);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            customer = new Customer
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                Password = reader["PasswordHash"].ToString(),
                                WalletBalance = reader["WalletBalance"] != DBNull.Value ? Convert.ToDecimal(reader["WalletBalance"]) : 0m,
                                ProfilePicture = reader["ProfilePicture"]?.ToString(),
                                SecondaryPhone = reader["SecondaryPhone"]?.ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Gender = reader["Gender"]?.ToString(),
                                JoinedDate = reader["JoinedDate"] != DBNull.Value ? Convert.ToDateTime(reader["JoinedDate"]) : DateTime.Now
                            };
                        }
                    }
                }
            }
            return customer;
        }

        public Customer GetCustomerByPhone(string phone)
        {
            Customer customer = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerByPhone"))
                {
                    command.Parameters.AddWithValue("p_Phone", phone);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            customer = new Customer
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                Password = reader["PasswordHash"].ToString(),
                                WalletBalance = reader["WalletBalance"] != DBNull.Value ? Convert.ToDecimal(reader["WalletBalance"]) : 0m,
                                ProfilePicture = reader["ProfilePicture"]?.ToString(),
                                SecondaryPhone = reader["SecondaryPhone"]?.ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Gender = reader["Gender"]?.ToString(),
                                JoinedDate = reader["JoinedDate"] != DBNull.Value ? Convert.ToDateTime(reader["JoinedDate"]) : DateTime.Now
                            };
                        }
                    }
                }
            }
            return customer;
        }
        
        public List<Location> GetLocations()
        {
            // Try cache first
            if (_cache != null && _cache.TryGetValue(LocationsCacheKey, out List<Location> cachedLocations))
            {
                return cachedLocations;
            }

            var locations = new List<Location>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerLocationsFromVendors"))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var address = reader["Address"].ToString();
                            var parts = address.Split(',');
                            var city = parts.Length > 1 ? parts[1].Trim() : parts[0].Trim();
                            
                            locations.Add(new Location
                            {
                                PinCode = reader["PinCode"].ToString(),
                                DisplayName = $"{city} ({reader["PinCode"]})"
                            });
                        }
                    }
                }
            }

            // Cache result for 30 minutes to reduce DB load
            if (_cache != null)
            {
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(30));

                _cache.Set(LocationsCacheKey, locations, cacheOptions);
            }

            return locations;
        }
        
        public Customer GetCustomerById(string customerId)
        {
            Customer customer = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerById"))
                {
                    command.Parameters.AddWithValue("p_Id", customerId);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            customer = new Customer
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                Password = reader["PasswordHash"].ToString(),
                                WalletBalance = reader["WalletBalance"] != DBNull.Value ? Convert.ToDecimal(reader["WalletBalance"]) : 0m,
                                ProfilePicture = reader["ProfilePicture"]?.ToString(),
                                SecondaryPhone = reader["SecondaryPhone"]?.ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Gender = reader["Gender"]?.ToString(),
                                JoinedDate = reader["JoinedDate"] != DBNull.Value ? Convert.ToDateTime(reader["JoinedDate"]) : DateTime.Now
                            };
                        }
                    }
                }
            }
            return customer;
        }
        
        public void AddMoneyToWallet(string customerId, decimal amount, string description)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_AddMoneyToWallet"))
                {
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    command.Parameters.AddWithValue("p_Amount", amount);
                    command.Parameters.AddWithValue("p_Description", description);
                    command.Parameters.AddWithValue("p_TransactionId", Guid.NewGuid().ToString());
                    command.ExecuteNonQuery();
                }
            }
        }
        
        public List<WalletTransaction> GetWalletTransactions(string ownerId, string ownerType = "Customer", int limit = 10)
        {
            var transactions = new List<WalletTransaction>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetWalletTransactions"))
                {
                    command.Parameters.AddWithValue("p_OwnerId", ownerId);
                    command.Parameters.AddWithValue("p_OwnerType", ownerType);
                    command.Parameters.AddWithValue("p_Limit", limit);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            transactions.Add(new WalletTransaction
                            {
                                Id = reader["Id"].ToString(),
                                CustomerId = reader["CustomerId"] != DBNull.Value ? reader["CustomerId"].ToString() : null,
                                VendorId = reader.HasColumn("VendorId") && reader["VendorId"] != DBNull.Value ? reader["VendorId"].ToString() : null,
                                TransactionType = reader["TransactionType"].ToString(),
                                Amount = Convert.ToDecimal(reader["Amount"]),
                                Description = reader["Description"]?.ToString(),
                                TransactionDate = Convert.ToDateTime(reader["TransactionDate"]),
                                BookingId = reader["BookingId"] != DBNull.Value ? reader["BookingId"].ToString() : null
                            });
                        }
                    }
                }
            }
            return transactions;
        }
        public void UpdateCustomerProfile(Customer customer)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateCustomerProfile"))
                {
                    command.Parameters.AddWithValue("p_Id", customer.Id);
                    command.Parameters.AddWithValue("p_Name", customer.Name);
                    command.Parameters.AddWithValue("p_Phone", customer.Phone);
                    command.Parameters.AddWithValue("p_SecondaryPhone", (object)customer.SecondaryPhone ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_DateOfBirth", (object)customer.DateOfBirth ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_Gender", (object)customer.Gender ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_ProfilePicture", (object)customer.ProfilePicture ?? DBNull.Value);
                    
                    command.ExecuteNonQuery();
                }
            }
        }

        public List<Address> GetCustomerAddresses(string customerId)
        {
            var addresses = new List<Address>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetCustomerAddresses"))
                {
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            addresses.Add(new Address
                            {
                                Id = reader["Id"].ToString(),
                                CustomerId = reader["CustomerId"].ToString(),
                                Label = reader["Label"].ToString(),
                                RecipientName = reader["RecipientName"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                AddressLine1 = reader["AddressLine1"].ToString(),
                                AddressLine2 = reader["AddressLine2"]?.ToString(),
                                City = reader["City"].ToString(),
                                State = reader["State"].ToString(),
                                PinCode = reader["PinCode"].ToString(),
                                IsDefault = Convert.ToBoolean(reader["IsDefault"]),
                                CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
                            });
                        }
                    }
                }
            }
            return addresses;
        }

        public void AddAddress(Address address)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var transaction = (MySqlTransaction)connection.BeginTransaction())
                {
                    try
                    {
                        if (address.IsDefault)
                        {
                            using (var cmd = DalSpCommand.Create(connection, "sp_ClearDefaultAddresses"))
                            {
                                cmd.Transaction = transaction;
                                cmd.Parameters.AddWithValue("p_CustomerId", address.CustomerId);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        using (var cmd = DalSpCommand.Create(connection, "sp_AddCustomerAddress"))
                        {
                            cmd.Transaction = transaction;
                            cmd.Parameters.AddWithValue("p_Id", address.Id);
                            cmd.Parameters.AddWithValue("p_CustomerId", address.CustomerId);
                            cmd.Parameters.AddWithValue("p_Label", address.Label);
                            cmd.Parameters.AddWithValue("p_RecipientName", address.RecipientName);
                            cmd.Parameters.AddWithValue("p_Phone", address.Phone);
                            cmd.Parameters.AddWithValue("p_AddressLine1", address.AddressLine1);
                            cmd.Parameters.AddWithValue("p_AddressLine2", (object)address.AddressLine2 ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("p_City", address.City);
                            cmd.Parameters.AddWithValue("p_State", address.State);
                            cmd.Parameters.AddWithValue("p_PinCode", address.PinCode);
                            cmd.Parameters.AddWithValue("p_IsDefault", address.IsDefault ? 1 : 0);
                            cmd.ExecuteNonQuery();
                        }
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public void DeleteAddress(string addressId, string customerId)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_DeleteCustomerAddress"))
                {
                    command.Parameters.AddWithValue("p_Id", addressId);
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    command.ExecuteNonQuery();
                }
            }
        }

        private static string FormatBookingTime(object value)
        {
            if (value is TimeSpan ts) return ts.ToString(@"hh\:mm");
            var s = value.ToString();
            if (s.Length >= 5) return s.Substring(0, 5);
            return s;
        }

        private static string TryGetString(IDataReader reader, string column)
        {
            try
            {
                var ordinal = reader.GetOrdinal(column);
                return reader.IsDBNull(ordinal) ? "" : reader.GetString(ordinal);
            }
            catch (IndexOutOfRangeException)
            {
                return "";
            }
        }

        private static decimal? TryGetDecimal(IDataReader reader, string column)
        {
            try
            {
                var ordinal = reader.GetOrdinal(column);
                return reader.IsDBNull(ordinal) ? (decimal?)null : Convert.ToDecimal(reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                return null;
            }
        }
    }
}
