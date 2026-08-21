using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using MySql.Data.MySqlClient;
using PartyClap.Models;
using PartyClap.Services;

namespace PartyClap.DAL
{
    public class VendorDAL
    {
        private readonly DBHelper _dbHelper;

        public VendorDAL(DBHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public void RegisterVendor(Vendor vendor)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_RegisterVendor"))
                {
                    command.Parameters.AddWithValue("p_Id", vendor.Id);
                    command.Parameters.AddWithValue("p_Name", vendor.Name);
                    command.Parameters.AddWithValue("p_Email", vendor.Email);
                    command.Parameters.AddWithValue("p_Phone", vendor.Phone);
                    command.Parameters.AddWithValue("p_Address", vendor.Address ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_PinCode", vendor.PinCode);
                    command.Parameters.AddWithValue("p_IsRegistered", vendor.IsRegistered);
                    command.Parameters.AddWithValue("p_TrustScore", vendor.TrustScore);
                    command.Parameters.AddWithValue("p_WalletBalance", vendor.WalletBalance);
                    command.Parameters.AddWithValue("p_AccountHolderName", vendor.AccountHolderName ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_AccountNumber", vendor.AccountNumber ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_IfscCode", vendor.IfscCode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_UpiId", vendor.UpiId ?? (object)DBNull.Value);
                    command.ExecuteNonQuery();
                }
                
                // Save Service Locations
                if (vendor.ServiceLocations != null && vendor.ServiceLocations.Any())
                {
                    foreach (var pinCode in vendor.ServiceLocations)
                    {
                        if (!string.IsNullOrWhiteSpace(pinCode))
                        {
                            using (var command = DalSpCommand.Create(connection, "sp_AddVendorServiceLocation"))
                            {
                                command.Parameters.AddWithValue("p_VendorId", vendor.Id);
                                command.Parameters.AddWithValue("p_PinCode", pinCode);
                                command.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
        }

        public List<Vendor> GetAllVendors()
        {
            var vendors = new List<Vendor>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetAllVendors"))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            vendors.Add(new Vendor
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"]?.ToString(),
                                Phone = reader["Phone"]?.ToString(),
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : null,
                                PinCode = reader["PinCode"] != DBNull.Value ? reader["PinCode"].ToString() : null,
                                IsRegistered = reader["IsRegistered"] != DBNull.Value && Convert.ToBoolean(reader["IsRegistered"]),
                                TrustScore = reader["TrustScore"] != DBNull.Value ? Convert.ToInt32(reader["TrustScore"]) : 100,
                                WalletBalance = reader["WalletBalance"] != DBNull.Value ? Convert.ToDecimal(reader["WalletBalance"]) : 0m,
                                ProfilePicture = reader["ProfilePicture"] != DBNull.Value ? reader["ProfilePicture"].ToString() : null
                            });
                        }
                    }
                }
            }
            return vendors;
        }

        public List<AdminVendorCalendarSummary> GetVendorCalendarSummaries(DateTime fromDate, DateTime toDate)
        {
            var vendors = GetAllVendors();
            var summaries = new List<AdminVendorCalendarSummary>();

            foreach (var vendor in vendors)
            {
                var schedule = GetVendorSchedule(vendor.Id, fromDate, toDate);
                var services = GetVendorServices(vendor.Id);
                summaries.Add(new AdminVendorCalendarSummary
                {
                    VendorId = vendor.Id,
                    VendorName = vendor.Name,
                    PinCode = vendor.PinCode,
                    Phone = vendor.Phone,
                    IsRegistered = vendor.IsRegistered,
                    ServiceCount = services.Count(s => s.Cost > 0),
                    BookedDays = schedule.Count(e => e.IsBooked),
                    UnderProcessDays = schedule.Count(e => e.IsUnderProcess),
                    AvailableDays = schedule.Count(e => !e.IsBooked && !e.IsUnderProcess && e.Date >= DateTime.Today)
                });
            }

            return summaries;
        }

        public Vendor GetVendor(string id)
        {
            Vendor vendor = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendor"))
                {
                    command.Parameters.AddWithValue("p_Id", id);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vendor = new Vendor
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                IsRegistered = Convert.ToBoolean(reader["IsRegistered"]),
                                TrustScore = Convert.ToInt32(reader["TrustScore"]),
                                WalletBalance = Convert.ToDecimal(reader["WalletBalance"]),
                                ProfilePicture = reader.HasColumn("ProfilePicture") && reader["ProfilePicture"] != DBNull.Value ? reader["ProfilePicture"].ToString() : null,
                                Address = reader.HasColumn("Address") && reader["Address"] != DBNull.Value ? reader["Address"].ToString() : null,
                                PinCode = reader.HasColumn("PinCode") && reader["PinCode"] != DBNull.Value ? reader["PinCode"].ToString() : null,
                                AccountHolderName = reader.HasColumn("AccountHolderName") && reader["AccountHolderName"] != DBNull.Value ? reader["AccountHolderName"].ToString() : null,
                                AccountNumber = reader.HasColumn("AccountNumber") && reader["AccountNumber"] != DBNull.Value ? reader["AccountNumber"].ToString() : null,
                                IfscCode = reader.HasColumn("IfscCode") && reader["IfscCode"] != DBNull.Value ? reader["IfscCode"].ToString() : null,
                                UpiId = reader.HasColumn("UpiId") && reader["UpiId"] != DBNull.Value ? reader["UpiId"].ToString() : null
                            };
                        }
                    }
                }
            }
            if (vendor != null)
            {
                vendor.ServiceLocations = GetVendorServiceLocations(id);
            }
            return vendor;
        }

        public List<string> GetVendorServiceLocations(string vendorId)
        {
            var pins = new List<string>();
            if (string.IsNullOrWhiteSpace(vendorId))
            {
                return pins;
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorServiceLocations"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["PinCode"] != DBNull.Value)
                            {
                                pins.Add(reader["PinCode"].ToString());
                            }
                        }
                    }
                }
            }
            return pins;
        }

        public void SetVendorServiceLocations(string vendorId, IEnumerable<string> pinCodes)
        {
            if (string.IsNullOrWhiteSpace(vendorId))
            {
                return;
            }

            var normalized = new HashSet<string>();
            if (pinCodes != null)
            {
                foreach (var pin in pinCodes)
                {
                    var code = VendorRegistrationRules.NormalizePinCode(pin);
                    if (!string.IsNullOrEmpty(code) && code.Length == 6)
                    {
                        normalized.Add(code);
                    }
                }
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var clear = DalSpCommand.Create(connection, "sp_ClearVendorServiceLocations"))
                {
                    clear.Parameters.AddWithValue("p_VendorId", vendorId);
                    clear.ExecuteNonQuery();
                }

                foreach (var pin in normalized)
                {
                    using (var add = DalSpCommand.Create(connection, "sp_AddVendorServiceLocation"))
                    {
                        add.Parameters.AddWithValue("p_VendorId", vendorId);
                        add.Parameters.AddWithValue("p_PinCode", pin);
                        add.ExecuteNonQuery();
                    }
                }
            }
        }
        
        public Vendor GetVendorByEmail(string email)
        {
            Vendor vendor = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorByEmail"))
                {
                    command.Parameters.AddWithValue("p_Email", email);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vendor = new Vendor
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                IsRegistered = Convert.ToBoolean(reader["IsRegistered"]),
                                TrustScore = Convert.ToInt32(reader["TrustScore"]),
                                WalletBalance = Convert.ToDecimal(reader["WalletBalance"]),
                                ProfilePicture = reader.HasColumn("ProfilePicture") && reader["ProfilePicture"] != DBNull.Value ? reader["ProfilePicture"].ToString() : null,
                                Address = reader.HasColumn("Address") && reader["Address"] != DBNull.Value ? reader["Address"].ToString() : null,
                                PinCode = reader.HasColumn("PinCode") && reader["PinCode"] != DBNull.Value ? reader["PinCode"].ToString() : null,
                                AccountHolderName = reader.HasColumn("AccountHolderName") && reader["AccountHolderName"] != DBNull.Value ? reader["AccountHolderName"].ToString() : null,
                                AccountNumber = reader.HasColumn("AccountNumber") && reader["AccountNumber"] != DBNull.Value ? reader["AccountNumber"].ToString() : null,
                                IfscCode = reader.HasColumn("IfscCode") && reader["IfscCode"] != DBNull.Value ? reader["IfscCode"].ToString() : null,
                                UpiId = reader.HasColumn("UpiId") && reader["UpiId"] != DBNull.Value ? reader["UpiId"].ToString() : null
                            };
                        }
                    }
                }
            }
            return vendor;
        }

        public bool HasVendorServices(string vendorId)
        {
            if (string.IsNullOrWhiteSpace(vendorId))
            {
                return false;
            }

            return GetVendorServices(vendorId).Any();
        }

        public int GetVendorActiveServiceCount(string vendorId)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorActiveServiceCount"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }

        /// <summary>
        /// Creates or updates a vendor contact record after mobile OTP verification.
        /// Used during the multi-step registration wizard before the full profile is submitted.
        /// </summary>
        public Vendor SaveVendorContactDraft(string firstName, string lastName, string email, string phone)
        {
            var nameParts = new[] { firstName?.Trim(), lastName?.Trim() }
                .Where(s => !string.IsNullOrWhiteSpace(s));
            var fullName = string.Join(" ", nameParts);

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();

                var existing = GetVendorByPhone(phone);
                if (existing != null)
                {
                    using (var command = DalSpCommand.Create(connection, "sp_UpdateVendorContactDraft"))
                    {
                        command.Parameters.AddWithValue("p_Id", existing.Id);
                        command.Parameters.AddWithValue("p_Name", fullName);
                        command.Parameters.AddWithValue("p_Email", email);
                        command.ExecuteNonQuery();
                    }

                    existing.Name = fullName;
                    existing.Email = email;
                    return existing;
                }

                var vendor = new Vendor
                {
                    Id = Guid.NewGuid().ToString(),
                    Name = fullName,
                    Email = email,
                    Phone = phone,
                    IsRegistered = false,
                    TrustScore = 100,
                    WalletBalance = 0
                };

                using (var command = DalSpCommand.Create(connection, "sp_InsertVendorContactDraft"))
                {
                    command.Parameters.AddWithValue("p_Id", vendor.Id);
                    command.Parameters.AddWithValue("p_Name", vendor.Name);
                    command.Parameters.AddWithValue("p_Email", vendor.Email);
                    command.Parameters.AddWithValue("p_Phone", vendor.Phone);
                    command.Parameters.AddWithValue("p_IsRegistered", vendor.IsRegistered ? 1 : 0);
                    command.Parameters.AddWithValue("p_TrustScore", vendor.TrustScore);
                    command.Parameters.AddWithValue("p_WalletBalance", vendor.WalletBalance);
                    command.ExecuteNonQuery();
                }

                return vendor;
            }
        }

        public Vendor GetVendorByPhone(string phone)
        {
            Vendor vendor = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorByPhone"))
                {
                    command.Parameters.AddWithValue("p_Phone", phone);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vendor = new Vendor
                            {
                                Id = reader["Id"].ToString(),
                                Name = reader["Name"].ToString(),
                                Email = reader["Email"].ToString(),
                                Phone = reader["Phone"].ToString(),
                                IsRegistered = Convert.ToBoolean(reader["IsRegistered"]),
                                TrustScore = Convert.ToInt32(reader["TrustScore"]),
                                WalletBalance = Convert.ToDecimal(reader["WalletBalance"]),
                                ProfilePicture = reader.HasColumn("ProfilePicture") && reader["ProfilePicture"] != DBNull.Value ? reader["ProfilePicture"].ToString() : null,
                                Address = reader.HasColumn("Address") && reader["Address"] != DBNull.Value ? reader["Address"].ToString() : null,
                                PinCode = reader.HasColumn("PinCode") && reader["PinCode"] != DBNull.Value ? reader["PinCode"].ToString() : null,
                                AccountHolderName = reader.HasColumn("AccountHolderName") && reader["AccountHolderName"] != DBNull.Value ? reader["AccountHolderName"].ToString() : null,
                                AccountNumber = reader.HasColumn("AccountNumber") && reader["AccountNumber"] != DBNull.Value ? reader["AccountNumber"].ToString() : null,
                                IfscCode = reader.HasColumn("IfscCode") && reader["IfscCode"] != DBNull.Value ? reader["IfscCode"].ToString() : null,
                                UpiId = reader.HasColumn("UpiId") && reader["UpiId"] != DBNull.Value ? reader["UpiId"].ToString() : null
                            };
                        }
                    }
                }
            }
            return vendor;
        }

        public void AddService(ServiceListing service)
        {
            if (FindExistingDuplicateServiceId(service) != null)
            {
                return;
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_AddService"))
                {
                    command.Parameters.AddWithValue("p_Id", service.Id);
                    command.Parameters.AddWithValue("p_VendorId", service.VendorId);
                    command.Parameters.AddWithValue("p_ServiceType", service.ServiceType);
                    command.Parameters.AddWithValue("p_Description", service.Description);
                    command.Parameters.AddWithValue("p_Cost", service.Cost);
                    command.Parameters.AddWithValue("p_Unit", service.Unit);
                    command.Parameters.AddWithValue("p_MediaUrl", service.MediaUrl ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_Attributes", service.Attributes ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_WeekendCost", service.WeekendCost ?? (object)DBNull.Value);
                    
                    command.ExecuteNonQuery();
                }
            }
        }

        public List<ServiceListing> GetVendorServices(string vendorId)
        {
            var services = new List<ServiceListing>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorServices"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    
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
                                WeekendCost = reader["WeekendCost"] != DBNull.Value ? Convert.ToDecimal(reader["WeekendCost"]) : (decimal?)null
                            });
                        }
                    }
                }
            }

            var deduped = ServiceDedupHelper.Deduplicate(services);
            if (deduped.Count < services.Count)
            {
                PurgeDuplicateServices(vendorId, deduped.Select(s => s.Id).ToHashSet(StringComparer.OrdinalIgnoreCase));
            }

            return deduped;
        }

        private string FindExistingDuplicateServiceId(ServiceListing service)
        {
            var existing = GetVendorServicesWithoutCleanup(service.VendorId);
            return existing
                .FirstOrDefault(s => ServiceDedupHelper.AreEquivalent(s, service))
                ?.Id;
        }

        private List<ServiceListing> GetVendorServicesWithoutCleanup(string vendorId)
        {
            var services = new List<ServiceListing>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorServicesUncleaned"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);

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
                                WeekendCost = reader["WeekendCost"] != DBNull.Value ? Convert.ToDecimal(reader["WeekendCost"]) : (decimal?)null
                            });
                        }
                    }
                }
            }

            return services;
        }

        private void PurgeDuplicateServices(string vendorId, HashSet<string> keepIds)
        {
            if (keepIds == null || keepIds.Count == 0)
            {
                return;
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_PurgeDuplicateServices"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.Parameters.AddWithValue("p_KeepIds", string.Join(",", keepIds));
                    command.ExecuteNonQuery();
                }
            }
        }

        public ServiceListing GetService(string serviceId)
        {
            ServiceListing service = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetService"))
                {
                    command.Parameters.AddWithValue("p_Id", serviceId);
                    
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            service = new ServiceListing
                            {
                                Id = reader["Id"].ToString(),
                                VendorId = reader["VendorId"].ToString(),
                                ServiceType = reader["ServiceType"].ToString(),
                                Description = reader["Description"].ToString(),
                                Cost = Convert.ToDecimal(reader["Cost"]),
                                Unit = reader["Unit"].ToString(),
                                MediaUrl = reader["MediaUrl"] != DBNull.Value ? reader["MediaUrl"].ToString() : null,
                                Attributes = reader["Attributes"] != DBNull.Value ? reader["Attributes"].ToString() : null,
                                WeekendCost = reader["WeekendCost"] != DBNull.Value ? Convert.ToDecimal(reader["WeekendCost"]) : (decimal?)null
                            };
                        }
                    }
                }
            }
            return service;
        }

        public void UpdateService(ServiceListing service)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateService"))
                {
                    command.Parameters.AddWithValue("p_Id", service.Id);
                    command.Parameters.AddWithValue("p_ServiceType", service.ServiceType);
                    command.Parameters.AddWithValue("p_Description", service.Description);
                    command.Parameters.AddWithValue("p_Cost", service.Cost);
                    command.Parameters.AddWithValue("p_Unit", service.Unit);
                    command.Parameters.AddWithValue("p_MediaUrl", service.MediaUrl ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_Attributes", service.Attributes ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_WeekendCost", service.WeekendCost ?? (object)DBNull.Value);
                    
                    command.ExecuteNonQuery();
                }
            }
        }

        public void DeleteService(string serviceId)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_DeleteService"))
                {
                    command.Parameters.AddWithValue("p_Id", serviceId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void EnsurePortfolioSchema()
        {
            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        CREATE TABLE IF NOT EXISTS PortfolioItems (
                            Id VARCHAR(36) NOT NULL PRIMARY KEY,
                            VendorId VARCHAR(36) NOT NULL,
                            MediaType VARCHAR(20) NOT NULL,
                            MediaUrl VARCHAR(500) NOT NULL,
                            Description TEXT NULL,
                            CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                            INDEX idx_portfolio_vendor (VendorId)
                        )";
                    command.ExecuteNonQuery();
                }
            }
        }

        public void EnsureBookingRefundSchema()
        {
            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())
            {
                connection.Open();
                AddColumnIfMissing(connection, "Bookings", "CancelledBy", "VARCHAR(20) NULL");
                AddColumnIfMissing(connection, "Bookings", "CancelledAt", "DATETIME NULL");
                AddColumnIfMissing(connection, "Bookings", "TotalPaidAtCancel", "DECIMAL(12,2) NOT NULL DEFAULT 0");
                AddColumnIfMissing(connection, "Bookings", "PolicyRefundPercent", "DECIMAL(5,2) NOT NULL DEFAULT 0");
                AddColumnIfMissing(connection, "Bookings", "RefundAmount", "DECIMAL(12,2) NOT NULL DEFAULT 0");
                AddColumnIfMissing(connection, "Bookings", "AdminRefundAmount", "DECIMAL(12,2) NULL");
                AddColumnIfMissing(connection, "Bookings", "RefundStatus", "VARCHAR(20) NULL");
                AddColumnIfMissing(connection, "Bookings", "RefundProcessedAt", "DATETIME NULL");
                AddColumnIfMissing(connection, "Bookings", "RefundProcessedBy", "VARCHAR(36) NULL");
                AddColumnIfMissing(connection, "Bookings", "CancelReason", "VARCHAR(500) NULL");
                AddColumnIfMissing(connection, "Bookings", "PendingPartyLocation", "VARCHAR(500) NULL");
                AddColumnIfMissing(connection, "Bookings", "PendingPartyPinCode", "VARCHAR(10) NULL");
                AddColumnIfMissing(connection, "Bookings", "PendingPartyLatitude", "DECIMAL(10,7) NULL");
                AddColumnIfMissing(connection, "Bookings", "PendingPartyLongitude", "DECIMAL(10,7) NULL");
                AddColumnIfMissing(connection, "Bookings", "LocationChangeStatus", "VARCHAR(20) NULL");
                AddColumnIfMissing(connection, "Bookings", "LocationChangeRequestedAt", "DATETIME NULL");
                AddColumnIfMissing(connection, "Bookings", "LocationChangeResolvedAt", "DATETIME NULL");
            }
        }

        public void AddPortfolioItem(PortfolioItem item)
        {
            EnsurePortfolioSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_AddPortfolioItem"))
                {
                    command.Parameters.AddWithValue("p_Id", item.Id);
                    command.Parameters.AddWithValue("p_VendorId", item.VendorId);
                    command.Parameters.AddWithValue("p_MediaType", item.MediaType);
                    command.Parameters.AddWithValue("p_MediaUrl", item.MediaUrl);
                    command.Parameters.AddWithValue("p_Description", item.Description);
                    command.ExecuteNonQuery();
                }
            }
        }

        public List<PortfolioItem> GetVendorPortfolio(string vendorId)
        {
            EnsurePortfolioSchema();
            var portfolio = new List<PortfolioItem>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorPortfolio"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            portfolio.Add(new PortfolioItem
                            {
                                Id = reader["Id"].ToString(),
                                VendorId = reader["VendorId"].ToString(),
                                MediaType = reader["MediaType"].ToString(),
                                MediaUrl = reader["MediaUrl"].ToString(),
                                Description = reader["Description"].ToString()
                            });
                        }
                    }
                }
            }
            return portfolio;
        }
        
        public void EnsureCalendarBlockSchema()
        {
            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = @"
                        CREATE TABLE IF NOT EXISTS VendorCalendarBlocks (
                            Id INT AUTO_INCREMENT PRIMARY KEY,
                            VendorId VARCHAR(36) NOT NULL,
                            BlockDate DATE NOT NULL,
                            StartTime VARCHAR(10) NULL,
                            EndTime VARCHAR(10) NULL,
                            IsAvailable TINYINT(1) NOT NULL DEFAULT 0,
                            IsHourly TINYINT(1) NOT NULL DEFAULT 0,
                            Label VARCHAR(120) NULL,
                            CreatedDate DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                            INDEX idx_vendor_date (VendorId, BlockDate)
                        )";
                    command.ExecuteNonQuery();
                }
                AddColumnIfMissing(connection, "VendorCalendarBlocks", "IsHourly", "TINYINT(1) NOT NULL DEFAULT 0");
            }
        }

        private void AddColumnIfMissing(MySqlConnection connection, string table, string column, string definition)
        {
            try
            {
                using (var check = connection.CreateCommand())
                {
                    check.CommandText = @"SELECT COUNT(1) FROM information_schema.columns
                                          WHERE table_schema = DATABASE()
                                            AND table_name = @Table
                                            AND column_name = @Column";
                    check.Parameters.AddWithValue("@Table", table);
                    check.Parameters.AddWithValue("@Column", column);
                    if (Convert.ToInt32(check.ExecuteScalar()) > 0) return;
                }
                using (var alter = connection.CreateCommand())
                {
                    alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition}";
                    alter.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding column {table}.{column}: {ex.Message}");
            }
        }

        public List<VendorCalendarBlock> GetVendorCalendarBlocks(string vendorId, DateTime fromDate, DateTime toDate)
        {
            EnsureCalendarBlockSchema();
            var blocks = new List<VendorCalendarBlock>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorCalendarBlocks"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.Parameters.AddWithValue("p_FromDate", fromDate.Date);
                    command.Parameters.AddWithValue("p_ToDate", toDate.Date);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            blocks.Add(new VendorCalendarBlock
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                VendorId = reader["VendorId"].ToString(),
                                BlockDate = Convert.ToDateTime(reader["BlockDate"]).Date,
                                StartTime = reader["StartTime"]?.ToString(),
                                EndTime = reader["EndTime"]?.ToString(),
                                IsAvailable = Convert.ToInt32(reader["IsAvailable"]) == 1,
                                IsHourly = reader["IsHourly"] != DBNull.Value && Convert.ToInt32(reader["IsHourly"]) == 1,
                                Label = reader["Label"]?.ToString(),
                                CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
                            });
                        }
                    }
                }
            }
            return blocks;
        }

        public void AddVendorCalendarBlock(VendorCalendarBlock block)
        {
            EnsureCalendarBlockSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_AddVendorCalendarBlock"))
                {
                    command.Parameters.AddWithValue("p_VendorId", block.VendorId);
                    command.Parameters.AddWithValue("p_BlockDate", block.BlockDate.Date);
                    command.Parameters.AddWithValue("p_StartTime", (object)block.StartTime ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_EndTime", (object)block.EndTime ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_IsAvailable", block.IsAvailable ? 1 : 0);
                    command.Parameters.AddWithValue("p_IsHourly", block.IsHourly ? 1 : 0);
                    command.Parameters.AddWithValue("p_Label", (object)block.Label ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_CreatedDate", block.CreatedDate);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void UpdateVendorCalendarBlock(VendorCalendarBlock block)
        {
            EnsureCalendarBlockSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateVendorCalendarBlock"))
                {
                    command.Parameters.AddWithValue("p_Id", block.Id);
                    command.Parameters.AddWithValue("p_VendorId", block.VendorId);
                    command.Parameters.AddWithValue("p_BlockDate", block.BlockDate.Date);
                    command.Parameters.AddWithValue("p_StartTime", (object)block.StartTime ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_EndTime", (object)block.EndTime ?? DBNull.Value);
                    command.Parameters.AddWithValue("p_IsAvailable", block.IsAvailable ? 1 : 0);
                    command.Parameters.AddWithValue("p_IsHourly", block.IsHourly ? 1 : 0);
                    command.Parameters.AddWithValue("p_Label", (object)block.Label ?? DBNull.Value);
                    command.ExecuteNonQuery();
                }
            }
        }

        public VendorCalendarBlock GetVendorCalendarBlock(int blockId, string vendorId)
        {
            EnsureCalendarBlockSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorCalendarBlock"))
                {
                    command.Parameters.AddWithValue("p_Id", blockId);
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new VendorCalendarBlock
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                VendorId = reader["VendorId"].ToString(),
                                BlockDate = Convert.ToDateTime(reader["BlockDate"]).Date,
                                StartTime = reader["StartTime"]?.ToString(),
                                EndTime = reader["EndTime"]?.ToString(),
                                IsAvailable = Convert.ToInt32(reader["IsAvailable"]) == 1,
                                IsHourly = reader["IsHourly"] != DBNull.Value && Convert.ToInt32(reader["IsHourly"]) == 1,
                                Label = reader["Label"]?.ToString(),
                                CreatedDate = Convert.ToDateTime(reader["CreatedDate"])
                            };
                        }
                    }
                }
            }
            return null;
        }

        public void DeleteVendorCalendarBlock(int blockId, string vendorId)
        {
            EnsureCalendarBlockSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_DeleteVendorCalendarBlock"))
                {
                    command.Parameters.AddWithValue("p_Id", blockId);
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public List<VendorScheduleEntry> GetVendorSchedule(string vendorId, DateTime fromDate, DateTime toDate)
        {
            var dayMap = new Dictionary<DateTime, VendorScheduleEntry>();

            void UpsertEntry(DateTime day, Action<VendorScheduleEntry> apply)
            {
                day = day.Date;
                if (!dayMap.TryGetValue(day, out var entry))
                {
                    entry = new VendorScheduleEntry { Date = day };
                    dayMap[day] = entry;
                }
                apply(entry);
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorSchedule"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.Parameters.AddWithValue("p_FromDate", fromDate.Date);
                    command.Parameters.AddWithValue("p_ToDate", toDate.Date);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var rangeStart = Convert.ToDateTime(reader["EventDay"]).Date;
                            var rangeEnd = reader["EventEndDay"] != DBNull.Value
                                ? Convert.ToDateTime(reader["EventEndDay"]).Date
                                : rangeStart;
                            var status = reader["Status"]?.ToString() ?? "";
                            var source = reader["Source"]?.ToString() ?? "";
                            var advancePaid = reader["AdvancePaid"] != DBNull.Value
                                ? Convert.ToDecimal(reader["AdvancePaid"])
                                : 0m;
                            var customerTotal = reader["CustomerTotalCost"] != DBNull.Value
                                ? Convert.ToDecimal(reader["CustomerTotalCost"])
                                : 0m;
                            var balancePaidOnApp = reader["BalancePaidOnApp"] != DBNull.Value
                                && Convert.ToBoolean(reader["BalancePaidOnApp"]);
                            var isBooked = VendorScheduleHelper.IsScheduleBooked(
                                status, source, advancePaid, customerTotal, balancePaidOnApp);
                            var isUnderProcess = VendorScheduleHelper.IsScheduleUnderProcess(
                                status, source, advancePaid, customerTotal, balancePaidOnApp);

                            for (var day = rangeStart; day <= rangeEnd; day = day.AddDays(1))
                            {
                                if (day < fromDate.Date || day > toDate.Date) continue;

                                UpsertEntry(day, entry =>
                                {
                                    var startT = reader["StartTime"] != DBNull.Value
                                        ? FormatBookingTime(reader["StartTime"]) : null;
                                    var endT = reader["EndTime"] != DBNull.Value
                                        ? FormatBookingTime(reader["EndTime"]) : null;

                                    entry.Slots.Add(new VendorScheduleSlot
                                    {
                                        SlotType = isBooked ? "booked" : "pending",
                                        StartTime = startT,
                                        EndTime = endT,
                                        CustomerName = reader["CustomerName"]?.ToString() ?? "Customer",
                                        CustomerPhone = reader["CustomerPhone"]?.ToString() ?? "",
                                        CustomerEmail = reader["CustomerEmail"]?.ToString() ?? "",
                                        ServiceType = reader["ServiceType"]?.ToString() ?? "",
                                        EventType = reader["EventType"]?.ToString() ?? "",
                                        PartyLocation = reader["PartyLocation"] != DBNull.Value
                                            ? reader["PartyLocation"].ToString() : null,
                                        PartyPinCode = reader["PartyPinCode"] != DBNull.Value
                                            ? reader["PartyPinCode"].ToString() : null,
                                        Source = source,
                                        Status = isBooked ? status : "Under Process",
                                        RelatedId = reader["RelatedId"]?.ToString(),
                                        TotalCost = reader["TotalCost"] != DBNull.Value
                                            ? Convert.ToDecimal(reader["TotalCost"]) : (decimal?)null,
                                        GuestCount = reader["GuestCount"] != DBNull.Value
                                            ? Convert.ToInt32(reader["GuestCount"]) : (int?)null,
                                        Editable = false
                                    });

                                    void ApplyReaderFields()
                                    {
                                        entry.CustomerName = reader["CustomerName"]?.ToString() ?? "Customer";
                                        entry.CustomerPhone = reader["CustomerPhone"]?.ToString() ?? "";
                                        entry.CustomerEmail = reader["CustomerEmail"]?.ToString() ?? "";
                                        entry.ServiceType = reader["ServiceType"]?.ToString() ?? "";
                                        entry.EventType = reader["EventType"]?.ToString() ?? "";
                                        entry.StartTime = startT;
                                        entry.EndTime = endT;
                                        entry.PartyLocation = reader["PartyLocation"] != DBNull.Value
                                            ? reader["PartyLocation"].ToString() : null;
                                        entry.PartyPinCode = reader["PartyPinCode"] != DBNull.Value
                                            ? reader["PartyPinCode"].ToString() : null;
                                        entry.EventRangeStart = reader["RangeStart"]?.ToString();
                                        entry.EventRangeEnd = reader["RangeEnd"]?.ToString();
                                        entry.DayCount = reader["DayCount"] != DBNull.Value
                                            ? Convert.ToInt32(reader["DayCount"]) : (int?)null;
                                        entry.GuestCount = reader["GuestCount"] != DBNull.Value
                                            ? Convert.ToInt32(reader["GuestCount"]) : (int?)null;
                                        entry.TotalCost = reader["TotalCost"] != DBNull.Value
                                            ? Convert.ToDecimal(reader["TotalCost"]) : (decimal?)null;
                                        entry.RelatedId = reader["RelatedId"]?.ToString();
                                    }

                                    if (isBooked)
                                    {
                                        entry.IsBooked = true;
                                        entry.IsUnderProcess = false;
                                        entry.Source = source;
                                        entry.Status = status;
                                        ApplyReaderFields();
                                    }
                                    else if (isUnderProcess && !entry.IsBooked)
                                    {
                                        entry.IsUnderProcess = true;
                                        entry.Source = source;
                                        entry.Status = "Under Process";
                                        ApplyReaderFields();
                                    }
                                });
                            }
                        }
                    }
                }
            }

            foreach (var block in GetVendorCalendarBlocks(vendorId, fromDate, toDate).Where(b => !b.IsAvailable))
            {
                var blockLabel = string.IsNullOrWhiteSpace(block.Label) ? "PartyClap" : block.Label.Trim();
                var slotType = VendorScheduleHelper.ResolveManualBlockSlotType(blockLabel);
                UpsertEntry(block.BlockDate, entry =>
                {
                    entry.Slots.Add(new VendorScheduleSlot
                    {
                        BlockId = block.Id,
                        SlotType = slotType,
                        StartTime = block.StartTime,
                        EndTime = block.EndTime,
                        Label = blockLabel,
                        IsHourly = block.IsHourly,
                        Editable = true,
                        Source = "Manual Block",
                        Status = slotType == "partyclap" ? "PartyClap" : "Blocked"
                    });

                    if (!entry.IsBooked && !entry.IsUnderProcess)
                    {
                        entry.IsBooked = true;
                        entry.IsUnderProcess = false;
                        entry.Source = "Manual Block";
                        entry.Status = "Blocked";
                        entry.Label = blockLabel;
                        entry.StartTime = block.StartTime;
                        entry.EndTime = block.EndTime;
                    }
                });
            }

            for (var day = fromDate.Date; day <= toDate.Date; day = day.AddDays(1))
            {
                if (!dayMap.ContainsKey(day))
                {
                    dayMap[day] = new VendorScheduleEntry { Date = day, IsBooked = false, IsUnderProcess = false };
                }
            }

            var entries = dayMap.Values.ToList();
            VendorScheduleHelper.ApplySlotExpiryRules(entries);
            entries.Sort((a, b) => a.Date.CompareTo(b.Date));
            return entries;
        }

        public List<Booking> GetVendorBookings(string vendorId)
        {
            var bookings = new List<Booking>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorBookings"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            bookings.Add(new Booking
                            {
                                Id = reader["Id"].ToString(),
                                CustomerId = reader["CustomerId"].ToString(),
                                VendorId = reader["VendorId"].ToString(),
                                ServiceId = reader["ServiceId"].ToString(),
                                BookingDate = Convert.ToDateTime(reader["BookingDate"]),
                                EventDate = Convert.ToDateTime(reader["EventDate"]),
                                VendorCost = Convert.ToDecimal(reader["VendorCost"]),
                                CustomerTotalCost = Convert.ToDecimal(reader["CustomerTotalCost"]),
                                AdvancePaid = Convert.ToDecimal(reader["AdvancePaid"]),
                                BalanceAmount = Convert.ToDecimal(reader["BalanceAmount"]),
                                Status = reader["Status"].ToString(),
                                BalancePaidOnApp = Convert.ToBoolean(reader["BalancePaidOnApp"])
                            });
                        }
                    }
                }
            }
            return bookings;
        }
        
        // Get bookings with customer details for vendor dashboard
        public List<Dictionary<string, object>> GetVendorBookingsWithCustomerDetails(string vendorId)
        {
            EnsureBookingRefundSchema();
            var bookings = new List<Dictionary<string, object>>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetVendorBookingsWithCustomerDetails"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var bookingDict = new Dictionary<string, object>
                            {
                                ["Id"] = reader["Id"].ToString(),
                                ["CustomerId"] = reader["CustomerId"].ToString(),
                                ["VendorId"] = reader["VendorId"].ToString(),
                                ["ServiceId"] = reader["ServiceId"].ToString(),
                                ["BookingDate"] = Convert.ToDateTime(reader["BookingDate"]),
                                ["EventDate"] = Convert.ToDateTime(reader["EventDate"]),
                                ["VendorCost"] = Convert.ToDecimal(reader["VendorCost"]),
                                ["CustomerTotalCost"] = Convert.ToDecimal(reader["CustomerTotalCost"]),
                                ["AdvancePaid"] = Convert.ToDecimal(reader["AdvancePaid"]),
                                ["BalanceAmount"] = Convert.ToDecimal(reader["BalanceAmount"]),
                                ["Status"] = reader["Status"].ToString(),
                                ["BalancePaidOnApp"] = Convert.ToBoolean(reader["BalancePaidOnApp"]),
                                ["CustomerName"] = reader["CustomerName"]?.ToString() ?? "Unknown Customer",
                                ["CustomerEmail"] = reader["CustomerEmail"]?.ToString() ?? "",
                                ["CustomerPhone"] = reader["CustomerPhone"]?.ToString() ?? "",
                                ["ServiceType"] = reader["ServiceType"]?.ToString() ?? "",
                                ["PartyLocation"] = reader["PartyLocation"] != DBNull.Value ? reader["PartyLocation"].ToString() : "",
                                ["PartyPinCode"] = reader["PartyPinCode"] != DBNull.Value ? reader["PartyPinCode"].ToString() : "",
                                ["PartyLatitude"] = reader["PartyLatitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLatitude"]) : (decimal?)null,
                                ["PartyLongitude"] = reader["PartyLongitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLongitude"]) : (decimal?)null,
                                ["EventEndDate"] = reader["EventEndDate"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EventEndDate"]) : null,
                                ["EventStartTime"] = reader["EventStartTime"] != DBNull.Value ? FormatBookingTime(reader["EventStartTime"]) : null,
                                ["EventEndTime"] = reader["EventEndTime"] != DBNull.Value ? FormatBookingTime(reader["EventEndTime"]) : null,
                                ["PendingPartyLocation"] = HasColumn(reader, "PendingPartyLocation") && reader["PendingPartyLocation"] != DBNull.Value ? reader["PendingPartyLocation"].ToString() : "",
                                ["PendingPartyPinCode"] = HasColumn(reader, "PendingPartyPinCode") && reader["PendingPartyPinCode"] != DBNull.Value ? reader["PendingPartyPinCode"].ToString() : "",
                                ["PendingPartyLatitude"] = HasColumn(reader, "PendingPartyLatitude") && reader["PendingPartyLatitude"] != DBNull.Value ? Convert.ToDecimal(reader["PendingPartyLatitude"]) : (decimal?)null,
                                ["PendingPartyLongitude"] = HasColumn(reader, "PendingPartyLongitude") && reader["PendingPartyLongitude"] != DBNull.Value ? Convert.ToDecimal(reader["PendingPartyLongitude"]) : (decimal?)null,
                                ["LocationChangeStatus"] = HasColumn(reader, "LocationChangeStatus") && reader["LocationChangeStatus"] != DBNull.Value ? reader["LocationChangeStatus"].ToString() : null,
                                ["LocationChangeRequestedAt"] = HasColumn(reader, "LocationChangeRequestedAt") && reader["LocationChangeRequestedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["LocationChangeRequestedAt"]) : null
                            };
                            bookings.Add(bookingDict);
                        }
                    }
                }
            }
            return bookings;
        }
        
        public Booking GetBooking(string bookingId)
        {
            EnsureBookingRefundSchema();
            Booking booking = null;
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetBooking"))
                {
                    command.Parameters.AddWithValue("p_Id", bookingId);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            booking = new Booking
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
                                BalancePaidOnApp = Convert.ToBoolean(reader["BalancePaidOnApp"]),
                                PartyLocation = reader["PartyLocation"] != DBNull.Value ? reader["PartyLocation"].ToString() : null,
                                PartyPinCode = reader["PartyPinCode"] != DBNull.Value ? reader["PartyPinCode"].ToString() : null,
                                PartyLatitude = reader["PartyLatitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLatitude"]) : (decimal?)null,
                                PartyLongitude = reader["PartyLongitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLongitude"]) : (decimal?)null
                            };
                            ApplyRefundFields(reader, booking);
                            ApplyLocationChangeFields(reader, booking);
                        }
                    }
                }
            }
            return booking;
        }
        
        public void AddBooking(Booking booking)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_AddBooking"))
                {
                    command.Parameters.AddWithValue("p_Id", booking.Id);
                    command.Parameters.AddWithValue("p_CustomerId", booking.CustomerId);
                    command.Parameters.AddWithValue("p_VendorId", booking.VendorId);
                    command.Parameters.AddWithValue("p_ServiceId", booking.ServiceId);
                    command.Parameters.AddWithValue("p_BookingDate", DateTime.Now);
                    command.Parameters.AddWithValue("p_EventDate", booking.EventDate);
                    command.Parameters.AddWithValue("p_VendorCost", booking.VendorCost);
                    command.Parameters.AddWithValue("p_CustomerTotalCost", booking.CustomerTotalCost);
                    command.Parameters.AddWithValue("p_AdvancePaid", booking.AdvancePaid);
                    command.Parameters.AddWithValue("p_BalanceAmount", booking.BalanceAmount);
                    command.Parameters.AddWithValue("p_Status", booking.Status);
                    command.Parameters.AddWithValue("p_BalancePaidOnApp", booking.BalancePaidOnApp);
                    command.ExecuteNonQuery();
                }
            }
        }
        
        public void UpdateBookingStatus(string bookingId, string status, decimal? vendorCost = null, decimal? customerTotalCost = null)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateBookingStatus"))
                {
                    command.Parameters.AddWithValue("p_Id", bookingId);
                    command.Parameters.AddWithValue("p_Status", status);
                    command.Parameters.AddWithValue("p_BalancePaidOnApp", false);
                    command.Parameters.AddWithValue("p_VendorCost", vendorCost ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_CustomerTotalCost", customerTotalCost ?? (object)DBNull.Value);
                    command.ExecuteNonQuery();
                }
            }
        }
        
        public void MarkAdvanceAsPaid(string bookingId)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_MarkAdvanceAsPaid"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void MarkBalanceAsPaid(string bookingId)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_MarkBalanceAsPaid"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.ExecuteNonQuery();
                }
            }
        }
        public void UpdateVendor(Vendor vendor)
        {
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_UpdateVendor"))
                {
                    command.Parameters.AddWithValue("p_Id", vendor.Id);
                    command.Parameters.AddWithValue("p_Name", vendor.Name);
                    command.Parameters.AddWithValue("p_Email", vendor.Email);
                    command.Parameters.AddWithValue("p_Phone", vendor.Phone);
                    command.Parameters.AddWithValue("p_ProfilePicture", vendor.ProfilePicture ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_Address", vendor.Address ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_PinCode", vendor.PinCode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_IsRegistered", vendor.IsRegistered ? 1 : 0);
                    command.Parameters.AddWithValue("p_TrustScore", vendor.TrustScore);
                    command.Parameters.AddWithValue("p_WalletBalance", vendor.WalletBalance);
                    command.Parameters.AddWithValue("p_AccountHolderName", vendor.AccountHolderName ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_AccountNumber", vendor.AccountNumber ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_IfscCode", vendor.IfscCode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_UpiId", vendor.UpiId ?? (object)DBNull.Value);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Atomically debits the vendor's wallet for a payout request and records a
        /// Debit transaction. The balance check lives inside the UPDATE (WalletBalance >= @Amount)
        /// so a vendor can never withdraw more than they hold, even under concurrent requests.
        /// Returns false when the amount is invalid or exceeds the available balance.
        /// </summary>
        public bool RequestPayout(string vendorId, decimal amount, string description)
        {
            if (string.IsNullOrEmpty(vendorId) || amount <= 0) return false;

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_RequestPayout"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.Parameters.AddWithValue("p_Amount", amount);
                    command.Parameters.AddWithValue("p_Description", description ?? "Payout request");
                    command.Parameters.AddWithValue("p_TransactionId", Guid.NewGuid().ToString());
                    var successParam = command.Parameters.Add("p_Success", MySqlDbType.Byte);
                    successParam.Direction = ParameterDirection.Output;
                    command.ExecuteNonQuery();
                    return Convert.ToInt32(successParam.Value) == 1;
                }
            }
        }

        public bool IsVendorServingPinCode(string vendorId, string partyPinCode)
        {
            if (string.IsNullOrWhiteSpace(vendorId) || string.IsNullOrWhiteSpace(partyPinCode))
            {
                return false;
            }

            var normalized = VendorRegistrationRules.NormalizePinCode(partyPinCode);
            if (string.IsNullOrEmpty(normalized) || normalized.Length != 6)
            {
                return false;
            }

            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_IsVendorServingPinCode"))
                {
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    command.Parameters.AddWithValue("p_PartyPinCode", normalized);
                    return Convert.ToInt32(command.ExecuteScalar()) > 0;
                }
            }
        }

        public bool CancelBookingByCustomer(string bookingId, string customerId, decimal totalPaid,
            decimal policyPercent, decimal refundAmount, string cancelReason)
        {
            EnsureBookingRefundSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_CancelBookingByCustomer"))
                {
                    command.Parameters.AddWithValue("p_Id", bookingId);
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    command.Parameters.AddWithValue("p_TotalPaid", totalPaid);
                    command.Parameters.AddWithValue("p_PolicyPercent", policyPercent);
                    command.Parameters.AddWithValue("p_RefundAmount", refundAmount);
                    command.Parameters.AddWithValue("p_CancelReason", cancelReason ?? (object)DBNull.Value);
                    var successParam = new MySql.Data.MySqlClient.MySqlParameter("p_Success", MySql.Data.MySqlClient.MySqlDbType.Byte)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(successParam);
                    command.ExecuteNonQuery();
                    return Convert.ToByte(successParam.Value) == 1;
                }
            }
        }

        public List<BookingRefundAdminItem> GetBookingRefundsForAdmin(string refundStatus = "Pending")
        {
            EnsureBookingRefundSchema();
            var items = new List<BookingRefundAdminItem>();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_GetBookingRefundsForAdmin"))
                {
                    command.Parameters.AddWithValue("p_RefundStatus", refundStatus ?? "Pending");
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(MapBookingRefundAdminItem(reader));
                        }
                    }
                }
            }
            return items;
        }

        public bool ProcessBookingRefund(string bookingId, string adminId, decimal adminAmount, string refundStatus)
        {
            EnsureBookingRefundSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_ProcessBookingRefund"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.Parameters.AddWithValue("p_AdminId", adminId);
                    command.Parameters.AddWithValue("p_AdminAmount", adminAmount);
                    command.Parameters.AddWithValue("p_RefundStatus", refundStatus);
                    var successParam = new MySql.Data.MySqlClient.MySqlParameter("p_Success", MySql.Data.MySqlClient.MySqlDbType.Byte)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(successParam);
                    command.ExecuteNonQuery();
                    return Convert.ToByte(successParam.Value) == 1;
                }
            }
        }

        public bool RequestBookingLocationChange(string bookingId, string customerId, string partyLocation, string partyPinCode,
            decimal? partyLatitude, decimal? partyLongitude)
        {
            EnsureBookingRefundSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_RequestBookingLocationChange"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.Parameters.AddWithValue("p_CustomerId", customerId);
                    command.Parameters.AddWithValue("p_PartyLocation", partyLocation?.Trim());
                    command.Parameters.AddWithValue("p_PartyPinCode", partyPinCode?.Trim());
                    command.Parameters.AddWithValue("p_PartyLatitude", partyLatitude ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("p_PartyLongitude", partyLongitude ?? (object)DBNull.Value);
                    var successParam = new MySql.Data.MySqlClient.MySqlParameter("p_Success", MySql.Data.MySqlClient.MySqlDbType.Byte)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(successParam);
                    command.ExecuteNonQuery();
                    return Convert.ToByte(successParam.Value) == 1;
                }
            }
        }

        public bool ApproveBookingLocationChange(string bookingId, string vendorId)
        {
            EnsureBookingRefundSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_ApproveBookingLocationChange"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    var successParam = new MySql.Data.MySqlClient.MySqlParameter("p_Success", MySql.Data.MySqlClient.MySqlDbType.Byte)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(successParam);
                    command.ExecuteNonQuery();
                    return Convert.ToByte(successParam.Value) == 1;
                }
            }
        }

        public bool RejectBookingLocationChange(string bookingId, string vendorId)
        {
            EnsureBookingRefundSchema();
            using (var connection = _dbHelper.CreateConnection())
            {
                connection.Open();
                using (var command = DalSpCommand.Create(connection, "sp_RejectBookingLocationChange"))
                {
                    command.Parameters.AddWithValue("p_BookingId", bookingId);
                    command.Parameters.AddWithValue("p_VendorId", vendorId);
                    var successParam = new MySql.Data.MySqlClient.MySqlParameter("p_Success", MySql.Data.MySqlClient.MySqlDbType.Byte)
                    {
                        Direction = System.Data.ParameterDirection.Output
                    };
                    command.Parameters.Add(successParam);
                    command.ExecuteNonQuery();
                    return Convert.ToByte(successParam.Value) == 1;
                }
            }
        }

        private static BookingRefundAdminItem MapBookingRefundAdminItem(System.Data.Common.DbDataReader reader)
        {
            return new BookingRefundAdminItem
            {
                BookingId = reader["BookingId"].ToString(),
                CustomerId = reader["CustomerId"].ToString(),
                CustomerName = reader["CustomerName"]?.ToString() ?? "Customer",
                CustomerEmail = reader["CustomerEmail"]?.ToString() ?? "",
                VendorId = reader["VendorId"].ToString(),
                VendorName = reader["VendorName"]?.ToString() ?? "Vendor",
                ServiceType = reader["ServiceType"]?.ToString() ?? "",
                EventDate = Convert.ToDateTime(reader["EventDate"]),
                CancelledAt = reader["CancelledAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["CancelledAt"]) : null,
                CancelledBy = reader["CancelledBy"]?.ToString(),
                CancelReason = reader["CancelReason"]?.ToString(),
                TotalPaidAtCancel = reader["TotalPaidAtCancel"] != DBNull.Value ? Convert.ToDecimal(reader["TotalPaidAtCancel"]) : 0m,
                PolicyRefundPercent = reader["PolicyRefundPercent"] != DBNull.Value ? Convert.ToDecimal(reader["PolicyRefundPercent"]) : 0m,
                RefundAmount = reader["RefundAmount"] != DBNull.Value ? Convert.ToDecimal(reader["RefundAmount"]) : 0m,
                AdminRefundAmount = reader["AdminRefundAmount"] != DBNull.Value ? (decimal?)Convert.ToDecimal(reader["AdminRefundAmount"]) : null,
                RefundStatus = reader["RefundStatus"]?.ToString(),
                RefundProcessedAt = reader["RefundProcessedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["RefundProcessedAt"]) : null,
                RefundProcessedBy = reader["RefundProcessedBy"]?.ToString(),
                BookingStatus = reader["BookingStatus"]?.ToString()
            };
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

        private static string FormatBookingTime(object value)
        {
            if (value is TimeSpan ts) return ts.ToString(@"hh\:mm");
            var s = value.ToString();
            if (s.Length >= 5) return s.Substring(0, 5);
            return s;
        }
    }
}
