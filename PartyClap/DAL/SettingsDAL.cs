using System;

using MySql.Data.MySqlClient;



namespace PartyClap.DAL

{

    /// <summary>

    /// Simple key/value application settings store (admin-configurable values

    /// such as the platform fee percentage).

    /// </summary>

    public class SettingsDAL

    {

        private readonly DBHelper _dbHelper;



        private static bool _schemaEnsured;

        private static readonly object _schemaLock = new object();



        private static readonly (string Key, string Value)[] Defaults = new[]

        {

            ("PlatformFeePercent", "10"),

            ("GstPercent", "18")

        };



        public SettingsDAL(DBHelper dbHelper)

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

                        using (var create = connection.CreateCommand())

                        {

                            create.CommandText = @"

                                CREATE TABLE IF NOT EXISTS AppSettings (

                                    SettingKey VARCHAR(64) PRIMARY KEY,

                                    SettingValue VARCHAR(255) NULL,

                                    UpdatedDate DATETIME DEFAULT CURRENT_TIMESTAMP

                                );";

                            create.ExecuteNonQuery();

                        }

                        foreach (var (key, value) in Defaults)

                        {

                            using (var seed = DalSpCommand.Create(connection, "sp_SeedAppSetting"))

                            {

                                seed.Parameters.AddWithValue("p_Key", key);

                                seed.Parameters.AddWithValue("p_Value", value);

                                seed.ExecuteNonQuery();

                            }

                        }

                    }

                    _schemaEnsured = true;

                }

                catch (Exception ex)

                {

                    Console.WriteLine($"Error in SettingsDAL.EnsureSchema: {ex.Message}");

                }

            }

        }



        public string GetValue(string key, string defaultValue = null)

        {

            EnsureSchema();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetAppSetting"))

                {

                    command.Parameters.AddWithValue("p_Key", key);

                    var result = command.ExecuteScalar();

                    if (result == null || result == DBNull.Value) return defaultValue;

                    return result.ToString();

                }

            }

        }



        public void SetValue(string key, string value)

        {

            EnsureSchema();

            using (var connection = (MySqlConnection)_dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_SetAppSetting"))

                {

                    command.Parameters.AddWithValue("p_Key", key);

                    command.Parameters.AddWithValue("p_Value", value);

                    command.ExecuteNonQuery();

                }

            }

        }

    }

}


