using System;

using System.Collections.Generic;

using System.Data;

using MySql.Data.MySqlClient;

using PartyClap.Models;



namespace PartyClap.DAL

{

    public class CartDAL

    {

        private readonly DBHelper _dbHelper;



        private static bool _schemaEnsured;

        private static readonly object _schemaLock = new object();



        public CartDAL(DBHelper dbHelper)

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

                                CREATE TABLE IF NOT EXISTS CartItems (

                                    Id INT AUTO_INCREMENT PRIMARY KEY,

                                    CookieId VARCHAR(64) NULL,

                                    CustomerId VARCHAR(36) NULL,

                                    ServiceId VARCHAR(36) NOT NULL,

                                    VendorId VARCHAR(36) NOT NULL,

                                    EventDate DATETIME NULL,

                                    EventStartTime VARCHAR(8) NULL,

                                    EventEndTime VARCHAR(8) NULL,

                                    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,

                                    INDEX idx_cart_customer (CustomerId),

                                    INDEX idx_cart_cookie (CookieId),

                                    INDEX idx_cart_service (ServiceId)

                                );";

                            command.ExecuteNonQuery();

                        }



                        AddColumnIfMissing(connection, "CartItems", "CustomerId", "VARCHAR(36) NULL");

                        AddColumnIfMissing(connection, "CartItems", "EventStartTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "CartItems", "EventEndTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "CartItems", "CreatedAt", "DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP");

                        AddColumnIfMissing(connection, "CartItems", "EventEndDate", "DATETIME NULL");

                        AddColumnIfMissing(connection, "Bookings", "EventStartTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "Bookings", "EventEndTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "Bookings", "EventEndDate", "DATETIME NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "EventEndDate", "DATETIME NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "EventStartTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "EventEndTime", "VARCHAR(8) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "DayCount", "INT NOT NULL DEFAULT 1");

                        AddColumnIfMissing(connection, "ServiceRequests", "TotalCost", "DECIMAL(12,2) NOT NULL DEFAULT 0");

                        AddColumnIfMissing(connection, "CartItems", "PartyLocation", "VARCHAR(500) NULL");

                        AddColumnIfMissing(connection, "CartItems", "PartyPinCode", "VARCHAR(10) NULL");

                        AddColumnIfMissing(connection, "CartItems", "PartyLatitude", "DECIMAL(10,7) NULL");

                        AddColumnIfMissing(connection, "CartItems", "PartyLongitude", "DECIMAL(10,7) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "PartyLocation", "VARCHAR(500) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "PartyPinCode", "VARCHAR(10) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "PartyLatitude", "DECIMAL(10,7) NULL");

                        AddColumnIfMissing(connection, "ServiceRequests", "PartyLongitude", "DECIMAL(10,7) NULL");

                        AddColumnIfMissing(connection, "Bookings", "PartyLocation", "VARCHAR(500) NULL");

                        AddColumnIfMissing(connection, "Bookings", "PartyPinCode", "VARCHAR(10) NULL");

                        AddColumnIfMissing(connection, "Bookings", "PartyLatitude", "DECIMAL(10,7) NULL");

                        AddColumnIfMissing(connection, "Bookings", "PartyLongitude", "DECIMAL(10,7) NULL");

                    }

                    _schemaEnsured = true;

                }

                catch (Exception ex)

                {

                    Console.WriteLine($"Error in CartDAL.EnsureSchema: {ex.Message}");

                }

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



        public void AddToCart(string customerId, string cookieId, string serviceId, string vendorId, DateTime? eventDate,

            string partyLocation = null, string partyPinCode = null, decimal? partyLatitude = null, decimal? partyLongitude = null,
            DateTime? eventEndDate = null)

        {

            EnsureSchema();

            var endDate = eventEndDate ?? eventDate;

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();



                if (!string.IsNullOrWhiteSpace(customerId))

                {

                    using (var command = DalSpCommand.Create(connection, "sp_AddToCartCustomer"))

                    {

                        command.Parameters.AddWithValue("p_CustomerId", customerId);

                        command.Parameters.AddWithValue("p_ServiceId", serviceId);

                        command.Parameters.AddWithValue("p_VendorId", vendorId);

                        command.Parameters.AddWithValue("p_EventDate", eventDate ?? (object)DBNull.Value);

                        command.Parameters.AddWithValue("p_EventEndDate", endDate ?? (object)DBNull.Value);

                        command.Parameters.AddWithValue("p_PartyLocation", string.IsNullOrWhiteSpace(partyLocation) ? (object)DBNull.Value : partyLocation.Trim());

                        command.Parameters.AddWithValue("p_PartyPinCode", string.IsNullOrWhiteSpace(partyPinCode) ? (object)DBNull.Value : partyPinCode.Trim());

                        command.Parameters.AddWithValue("p_PartyLatitude", partyLatitude ?? (object)DBNull.Value);

                        command.Parameters.AddWithValue("p_PartyLongitude", partyLongitude ?? (object)DBNull.Value);

                        command.ExecuteNonQuery();

                    }

                    return;

                }



                if (string.IsNullOrWhiteSpace(cookieId))

                {

                    return;

                }



                using (var command = DalSpCommand.Create(connection, "sp_AddToCartGuest"))

                {

                    command.Parameters.AddWithValue("p_CookieId", cookieId);

                    command.Parameters.AddWithValue("p_ServiceId", serviceId);

                    command.Parameters.AddWithValue("p_VendorId", vendorId);

                    command.Parameters.AddWithValue("p_EventDate", eventDate ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_EventEndDate", endDate ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_PartyLocation", string.IsNullOrWhiteSpace(partyLocation) ? (object)DBNull.Value : partyLocation.Trim());

                    command.Parameters.AddWithValue("p_PartyPinCode", string.IsNullOrWhiteSpace(partyPinCode) ? (object)DBNull.Value : partyPinCode.Trim());

                    command.Parameters.AddWithValue("p_PartyLatitude", partyLatitude ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_PartyLongitude", partyLongitude ?? (object)DBNull.Value);

                    command.ExecuteNonQuery();

                }

            }

        }



        public List<CartItem> GetCartItems(string customerId, string cookieId)

        {

            EnsureSchema();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = !string.IsNullOrWhiteSpace(customerId)

                    ? DalSpCommand.Create(connection, "sp_GetCartItemsByCustomer")

                    : DalSpCommand.Create(connection, "sp_GetCartItemsByCookie"))

                {

                    if (!string.IsNullOrWhiteSpace(customerId))

                    {

                        command.Parameters.AddWithValue("p_CustomerId", customerId);

                    }

                    else

                    {

                        command.Parameters.AddWithValue("p_CookieId", cookieId ?? string.Empty);

                    }



                    return ReadCartItems(command);

                }

            }

        }



        public void MergeGuestCart(string customerId, string cookieId)

        {

            if (string.IsNullOrWhiteSpace(customerId) || string.IsNullOrWhiteSpace(cookieId))

            {

                return;

            }



            EnsureSchema();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();



                var guestItems = new List<(int Id, string ServiceId)>();

                using (var select = DalSpCommand.Create(connection, "sp_GetGuestCartItemsForMerge"))

                {

                    select.Parameters.AddWithValue("p_CookieId", cookieId);

                    using (var reader = select.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            guestItems.Add((

                                Convert.ToInt32(reader["Id"]),

                                reader["ServiceId"].ToString()));

                        }

                    }

                }



                foreach (var guestItem in guestItems)

                {

                    using (var exists = DalSpCommand.Create(connection, "sp_CartItemExistsForCustomer"))

                    {

                        exists.Parameters.AddWithValue("p_CustomerId", customerId);

                        exists.Parameters.AddWithValue("p_ServiceId", guestItem.ServiceId);

                        var alreadyOwned = Convert.ToInt32(exists.ExecuteScalar()) > 0;

                        if (alreadyOwned)

                        {

                            using (var delete = DalSpCommand.Create(connection, "sp_DeleteCartItemById"))

                            {

                                delete.Parameters.AddWithValue("p_Id", guestItem.Id);

                                delete.ExecuteNonQuery();

                            }

                            continue;

                        }

                    }



                    using (var move = DalSpCommand.Create(connection, "sp_AssignGuestCartItemToCustomer"))

                    {

                        move.Parameters.AddWithValue("p_Id", guestItem.Id);

                        move.Parameters.AddWithValue("p_CustomerId", customerId);

                        move.ExecuteNonQuery();

                    }

                }

            }

        }



        private static List<CartItem> ReadCartItems(MySqlCommand command)

        {

            var items = new List<CartItem>();

            using (var reader = command.ExecuteReader())

            {

                while (reader.Read())

                {

                    items.Add(new CartItem

                    {

                        Id = Convert.ToInt32(reader["Id"]),

                        CookieId = reader["CookieId"] != DBNull.Value ? reader["CookieId"].ToString() : null,

                        CustomerId = reader["CustomerId"] != DBNull.Value ? reader["CustomerId"].ToString() : null,

                        ServiceId = reader["ServiceId"].ToString(),

                        VendorId = reader["VendorId"].ToString(),

                        ServiceType = reader["ServiceType"].ToString(),

                        VendorName = reader["VendorName"].ToString(),

                        Cost = Convert.ToDecimal(reader["Cost"]),

                        WeekendCost = reader["WeekendCost"] != DBNull.Value ? Convert.ToDecimal(reader["WeekendCost"]) : (decimal?)null,

                        EventDate = reader["EventDate"] != DBNull.Value ? Convert.ToDateTime(reader["EventDate"]) : (DateTime?)null,

                        EventEndDate = reader["EventEndDate"] != DBNull.Value ? Convert.ToDateTime(reader["EventEndDate"]) : (DateTime?)null,

                        EventStartTime = reader["EventStartTime"] != DBNull.Value ? FormatTime(reader["EventStartTime"]) : null,

                        EventEndTime = reader["EventEndTime"] != DBNull.Value ? FormatTime(reader["EventEndTime"]) : null,

                        Unit = reader["Unit"] != DBNull.Value ? reader["Unit"].ToString() : "Event",

                        MediaUrl = reader["MediaUrl"] != DBNull.Value ? reader["MediaUrl"].ToString() : null,

                        PartyLocation = reader["PartyLocation"] != DBNull.Value ? reader["PartyLocation"].ToString() : null,

                        PartyPinCode = reader["PartyPinCode"] != DBNull.Value ? reader["PartyPinCode"].ToString() : null,

                        PartyLatitude = reader["PartyLatitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLatitude"]) : (decimal?)null,

                        PartyLongitude = reader["PartyLongitude"] != DBNull.Value ? Convert.ToDecimal(reader["PartyLongitude"]) : (decimal?)null

                    });

                }

            }



            return items;

        }



        public bool RemoveFromCart(int cartItemId, string customerId = null, string cookieId = null)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_RemoveFromCartScoped"))

                {

                    command.Parameters.AddWithValue("p_CartItemId", cartItemId);

                    command.Parameters.AddWithValue("p_CustomerId", string.IsNullOrWhiteSpace(customerId) ? (object)DBNull.Value : customerId);

                    command.Parameters.AddWithValue("p_CookieId", string.IsNullOrWhiteSpace(cookieId) ? (object)DBNull.Value : cookieId);

                    var affected = Convert.ToInt32(command.ExecuteScalar());

                    return affected > 0;

                }

            }

        }



        public void ClearCart(string customerId, string cookieId)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = !string.IsNullOrWhiteSpace(customerId)

                    ? DalSpCommand.Create(connection, "sp_ClearCartByCustomer")

                    : DalSpCommand.Create(connection, "sp_ClearCartByCookie"))

                {

                    if (!string.IsNullOrWhiteSpace(customerId))

                    {

                        command.Parameters.AddWithValue("p_CustomerId", customerId);

                    }

                    else

                    {

                        command.Parameters.AddWithValue("p_CookieId", cookieId ?? string.Empty);

                    }

                    command.ExecuteNonQuery();

                }

            }

        }



        public void UpdateCartItemDate(int cartItemId, DateTime? eventDate)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_UpdateCartItemDate"))

                {

                    command.Parameters.AddWithValue("p_CartItemId", cartItemId);

                    command.Parameters.AddWithValue("p_EventDate", eventDate ?? (object)DBNull.Value);

                    command.ExecuteNonQuery();

                }

            }

        }



        public void UpdateCartItemSchedule(int cartItemId, DateTime? eventDate, DateTime? eventEndDate, string startTime, string endTime,

            string partyLocation = null, string partyPinCode = null, decimal? partyLatitude = null, decimal? partyLongitude = null)

        {

            EnsureSchema();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_UpdateCartItemSchedule"))

                {

                    command.Parameters.AddWithValue("p_CartItemId", cartItemId);

                    command.Parameters.AddWithValue("p_EventDate", eventDate ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_EventEndDate", eventEndDate ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_StartTime", string.IsNullOrWhiteSpace(startTime) ? (object)DBNull.Value : startTime);

                    command.Parameters.AddWithValue("p_EndTime", string.IsNullOrWhiteSpace(endTime) ? (object)DBNull.Value : endTime);

                    command.Parameters.AddWithValue("p_PartyLocation", string.IsNullOrWhiteSpace(partyLocation) ? (object)DBNull.Value : partyLocation.Trim());

                    command.Parameters.AddWithValue("p_PartyPinCode", string.IsNullOrWhiteSpace(partyPinCode) ? (object)DBNull.Value : partyPinCode.Trim());

                    command.Parameters.AddWithValue("p_PartyLatitude", partyLatitude ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_PartyLongitude", partyLongitude ?? (object)DBNull.Value);

                    command.ExecuteNonQuery();

                }

            }

        }



        public void UpdateBookingSchedule(string bookingId, string startTime, string endTime, DateTime? eventEndDate = null,

            string partyLocation = null, string partyPinCode = null, decimal? partyLatitude = null, decimal? partyLongitude = null)

        {

            if (string.IsNullOrWhiteSpace(bookingId)) return;

            EnsureSchema();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_UpdateBookingSchedule"))

                {

                    command.Parameters.AddWithValue("p_BookingId", bookingId);

                    command.Parameters.AddWithValue("p_StartTime", string.IsNullOrWhiteSpace(startTime) ? (object)DBNull.Value : startTime);

                    command.Parameters.AddWithValue("p_EndTime", string.IsNullOrWhiteSpace(endTime) ? (object)DBNull.Value : endTime);

                    command.Parameters.AddWithValue("p_EventEndDate", eventEndDate ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_PartyLocation", string.IsNullOrWhiteSpace(partyLocation) ? (object)DBNull.Value : partyLocation.Trim());

                    command.Parameters.AddWithValue("p_PartyPinCode", string.IsNullOrWhiteSpace(partyPinCode) ? (object)DBNull.Value : partyPinCode.Trim());

                    command.Parameters.AddWithValue("p_PartyLatitude", partyLatitude ?? (object)DBNull.Value);

                    command.Parameters.AddWithValue("p_PartyLongitude", partyLongitude ?? (object)DBNull.Value);

                    command.ExecuteNonQuery();

                }

            }

        }



        private static string FormatTime(object value)

        {

            if (value is TimeSpan ts) return ts.ToString(@"hh\:mm");

            var s = value.ToString();

            if (s.Length >= 5) return s.Substring(0, 5);

            return s;

        }

    }

}


