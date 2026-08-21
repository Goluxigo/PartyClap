using System;

using System.Data;

using MySql.Data.MySqlClient;

using PartyClap.Models;

using System.Collections.Generic;



namespace PartyClap.DAL

{

    public class AdminDAL

    {

        private readonly DBHelper _dbHelper;



        public AdminDAL(DBHelper dbHelper)

        {

            _dbHelper = dbHelper;

        }



        public Admin GetAdminByEmail(string email)

        {

            Admin admin = null;

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetAdminByEmail"))

                {

                    command.Parameters.AddWithValue("p_Email", email);

                    

                    using (var reader = command.ExecuteReader())

                    {

                        if (reader.Read())

                        {

                            admin = new Admin

                            {

                                Id = reader["Id"].ToString(),

                                Email = reader["Email"].ToString(),

                                PasswordHash = reader["PasswordHash"].ToString()

                            };

                        }

                    }

                }

            }

            return admin;

        }



        public int GetAdminCount()

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetAdminCount"))

                {

                    return Convert.ToInt32(command.ExecuteScalar());

                }

            }

        }



        public void UpdateAdminPasswordHash(string adminId, string passwordHash)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_UpdateAdminPasswordHash"))

                {

                    command.Parameters.AddWithValue("p_Id", adminId);

                    command.Parameters.AddWithValue("p_PasswordHash", passwordHash);

                    command.ExecuteNonQuery();

                }

            }

        }



        public void RegisterAdmin(Admin admin)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_RegisterAdmin"))

                {

                    command.Parameters.AddWithValue("p_Id", admin.Id);

                    command.Parameters.AddWithValue("p_Email", admin.Email);

                    command.Parameters.AddWithValue("p_PasswordHash", admin.PasswordHash);

                    command.ExecuteNonQuery();

                }

            }

        }



        public List<AllowedPinCode> GetAllowedPinCodes()

        {

            var codes = new List<AllowedPinCode>();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetAllowedPinCodes"))

                {

                    using (var reader = command.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            codes.Add(new AllowedPinCode { 

                                PinCode = reader["PinCode"].ToString(),

                                CityName = reader["CityName"]?.ToString() 

                            });

                        }

                    }

                }

            }

            return codes;

        }



        public void AddAllowedPinCode(string pinCode, string cityName)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_AddAllowedPinCode"))

                {

                    command.Parameters.AddWithValue("p_PinCode", pinCode);

                    command.Parameters.AddWithValue("p_CityName", cityName);

                    command.ExecuteNonQuery();

                }

            }

        }



        public void DeleteAllowedPinCode(string pinCode)

        {

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_DeleteAllowedPinCode"))

                {

                    command.Parameters.AddWithValue("p_PinCode", pinCode);

                    command.ExecuteNonQuery();

                }

            }

        }

    }

}


