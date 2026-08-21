using System;

using System.Collections.Generic;

using System.Data;

using MySql.Data.MySqlClient;

using PartyClap.Models;



namespace PartyClap.DAL

{

    public class StateDAL

    {

        private readonly DBHelper _dbHelper;



        private static bool _schemaEnsured;

        private static readonly object _schemaLock = new object();



        private static readonly (string Name, string Code)[] IndianStates = new[]

        {

            ("Andhra Pradesh", "AP"), ("Arunachal Pradesh", "AR"), ("Assam", "AS"),

            ("Bihar", "BR"), ("Chhattisgarh", "CG"), ("Goa", "GA"), ("Gujarat", "GJ"),

            ("Haryana", "HR"), ("Himachal Pradesh", "HP"), ("Jharkhand", "JH"),

            ("Karnataka", "KA"), ("Kerala", "KL"), ("Madhya Pradesh", "MP"),

            ("Maharashtra", "MH"), ("Manipur", "MN"), ("Meghalaya", "ML"),

            ("Mizoram", "MZ"), ("Nagaland", "NL"), ("Odisha", "OD"), ("Punjab", "PB"),

            ("Rajasthan", "RJ"), ("Sikkim", "SK"), ("Tamil Nadu", "TN"),

            ("Telangana", "TS"), ("Tripura", "TR"), ("Uttar Pradesh", "UP"),

            ("Uttarakhand", "UK"), ("West Bengal", "WB"),

            ("Andaman and Nicobar Islands", "AN"), ("Chandigarh", "CH"),

            ("Dadra and Nagar Haveli and Daman and Diu", "DH"), ("Delhi", "DL"),

            ("Jammu and Kashmir", "JK"), ("Ladakh", "LA"), ("Lakshadweep", "LD"),

            ("Puducherry", "PY")

        };



        public StateDAL(DBHelper dbHelper)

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



                        ExecuteNonQuery(connection, @"

                            CREATE TABLE IF NOT EXISTS States (

                                Id INT AUTO_INCREMENT PRIMARY KEY,

                                Name VARCHAR(100) NOT NULL UNIQUE,

                                Code VARCHAR(10) NULL,

                                IsEnabled TINYINT(1) NOT NULL DEFAULT 1,

                                CreatedDate DATETIME DEFAULT CURRENT_TIMESTAMP

                            );");



                        SeedStates(connection);

                        EnsureLocationIndexes(connection);

                    }

                    _schemaEnsured = true;

                }

                catch (Exception ex)

                {

                    Console.WriteLine($"Error in StateDAL.EnsureSchema: {ex.Message}");

                }

            }

        }



        private void SeedStates(MySqlConnection connection)

        {

            foreach (var (name, code) in IndianStates)

            {

                using (var command = DalSpCommand.Create(connection, "sp_SeedStateRow"))

                {

                    command.Parameters.AddWithValue("p_Name", name);

                    command.Parameters.AddWithValue("p_Code", code);

                    command.ExecuteNonQuery();

                }

            }

        }



        private void EnsureLocationIndexes(MySqlConnection connection)

        {

            CreateIndexIfMissing(connection, "Locations", "idx_locations_state", "State");

            CreateIndexIfMissing(connection, "Locations", "idx_locations_city", "City");

        }



        private void CreateIndexIfMissing(MySqlConnection connection, string table, string indexName, string column)

        {

            try

            {

                using (var check = connection.CreateCommand())

                {

                    check.CommandText = @"SELECT COUNT(1) FROM information_schema.statistics

                                          WHERE table_schema = DATABASE()

                                            AND table_name = @Table

                                            AND index_name = @Index";

                    check.Parameters.AddWithValue("@Table", table);

                    check.Parameters.AddWithValue("@Index", indexName);

                    var exists = Convert.ToInt32(check.ExecuteScalar()) > 0;

                    if (exists) return;

                }

                ExecuteNonQuery(connection, $"CREATE INDEX {indexName} ON {table} ({column});");

            }

            catch (Exception ex)

            {

                Console.WriteLine($"Error creating index {indexName}: {ex.Message}");

            }

        }



        private static void ExecuteNonQuery(MySqlConnection connection, string sql)

        {

            using (var command = connection.CreateCommand())

            {

                command.CommandText = sql;

                command.ExecuteNonQuery();

            }

        }



        public List<State> GetAllStates()

        {

            EnsureSchema();

            var states = new List<State>();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetAllStates"))

                {

                    using (var reader = command.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            states.Add(new State

                            {

                                Id = Convert.ToInt32(reader["Id"]),

                                Name = reader["Name"].ToString(),

                                Code = reader["Code"]?.ToString(),

                                IsEnabled = Convert.ToBoolean(reader["IsEnabled"]),

                                CityCount = Convert.ToInt32(reader["CityCount"]),

                                PinCodeCount = Convert.ToInt32(reader["PinCodeCount"])

                            });

                        }

                    }

                }

            }

            return states;

        }



        public List<string> GetEnabledStateNames()

        {

            EnsureSchema();

            var names = new List<string>();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetEnabledStateNames"))

                {

                    using (var reader = command.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            names.Add(reader["Name"].ToString());

                        }

                    }

                }

            }

            return names;

        }



        public void SetStateEnabled(int id, bool enabled)

        {

            EnsureSchema();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_SetStateEnabled"))

                {

                    command.Parameters.AddWithValue("p_Id", id);

                    command.Parameters.AddWithValue("p_Enabled", enabled ? 1 : 0);

                    command.ExecuteNonQuery();

                }

            }

        }



        public void SetAllStatesEnabled(bool enabled)

        {

            EnsureSchema();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_SetAllStatesEnabled"))

                {

                    command.Parameters.AddWithValue("p_Enabled", enabled ? 1 : 0);

                    command.ExecuteNonQuery();

                }

            }

        }



        public bool IsStateEnabled(string stateName)

        {

            if (string.IsNullOrWhiteSpace(stateName)) return false;

            EnsureSchema();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_IsStateEnabled"))

                {

                    command.Parameters.AddWithValue("p_Name", stateName.Trim());

                    var result = command.ExecuteScalar();

                    if (result == null || result == DBNull.Value) return false;

                    return Convert.ToBoolean(result);

                }

            }

        }



        public string GetStateByPinCode(string pinCode)

        {

            if (string.IsNullOrWhiteSpace(pinCode)) return null;

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetStateByPinCode"))

                {

                    command.Parameters.AddWithValue("p_PinCode", pinCode.Trim());

                    var result = command.ExecuteScalar();

                    return result == null || result == DBNull.Value ? null : result.ToString();

                }

            }

        }



        public int ImportLocations(IEnumerable<Location> rows)

        {

            EnsureSchema();

            int processed = 0;

            var newStates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);



            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var transaction = connection.BeginTransaction())

                {

                    foreach (var row in rows)

                    {

                        if (row == null || string.IsNullOrWhiteSpace(row.PinCode)) continue;



                        using (var command = DalSpCommand.Create(connection, "sp_ImportLocationRow"))

                        {

                            command.Transaction = transaction;

                            command.Parameters.AddWithValue("p_PinCode", Trunc(row.PinCode, 10));

                            command.Parameters.AddWithValue("p_AreaName", Trunc(row.AreaName ?? "", 100));

                            command.Parameters.AddWithValue("p_City", Trunc(row.City ?? "", 50));

                            command.Parameters.AddWithValue("p_State", Trunc(row.State ?? "", 50));

                            command.ExecuteNonQuery();

                        }



                        if (!string.IsNullOrWhiteSpace(row.State))

                        {

                            newStates.Add(row.State.Trim());

                        }

                        processed++;

                    }



                    transaction.Commit();

                }



                foreach (var state in newStates)

                {

                    using (var command = DalSpCommand.Create(connection, "sp_RegisterStateFromImport"))

                    {

                        command.Parameters.AddWithValue("p_Name", Trunc(state, 100));

                        command.ExecuteNonQuery();

                    }

                }

            }

            return processed;

        }



        private static string Trunc(string value, int max)

        {

            if (string.IsNullOrEmpty(value)) return value ?? "";

            value = value.Trim();

            return value.Length > max ? value.Substring(0, max) : value;

        }

    }

}


