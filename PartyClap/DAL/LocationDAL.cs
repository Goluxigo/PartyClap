using System;

using System.Collections.Generic;

using System.Data;

using MySql.Data.MySqlClient;

using PartyClap.Models;



namespace PartyClap.DAL

{

    public class LocationDAL

    {

        private readonly DBHelper _dbHelper;



        public LocationDAL(DBHelper dbHelper)

        {

            _dbHelper = dbHelper;

        }



        public List<Location> GetLocations()

        {

            var locations = new List<Location>();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_GetLocations"))

                {

                    using (var reader = command.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            locations.Add(new Location

                            {

                                PinCode = reader["PinCode"].ToString(),

                                AreaName = reader["AreaName"].ToString(),

                                City = reader["City"].ToString(),

                                State = reader["State"].ToString()

                            });

                        }

                    }

                }

            }

            return locations;

        }



        public List<string> GetStates()

        {

            var states = new List<string>();

            try

            {

                using (var connection = _dbHelper.CreateConnection())

                {

                    connection.Open();

                    using (var command = DalSpCommand.Create(connection, "sp_GetStates"))

                    {

                        using (var reader = command.ExecuteReader())

                        {

                            while (reader.Read())

                            {

                                var state = reader["State"]?.ToString();

                                if (!string.IsNullOrWhiteSpace(state))

                                {

                                    states.Add(state);

                                }

                            }

                        }

                    }

                }

            }

            catch (Exception ex)

            {

                System.Diagnostics.Debug.WriteLine($"Error in GetStates: {ex.Message}");

                Console.WriteLine($"Error in GetStates: {ex.Message}");

            }

            return states;

        }



        public List<string> GetCitiesByState(string state)

        {

            var cities = new List<string>();

            if (string.IsNullOrWhiteSpace(state))

            {

                return cities;

            }

            

            try

            {

                using (var connection = _dbHelper.CreateConnection())

                {

                    connection.Open();

                    using (var command = DalSpCommand.Create(connection, "sp_GetCitiesByState"))

                    {

                        command.Parameters.AddWithValue("p_State", state.Trim());

                        using (var reader = command.ExecuteReader())

                        {

                            while (reader.Read())

                            {

                                var city = reader["City"]?.ToString();

                                if (!string.IsNullOrWhiteSpace(city))

                                {

                                    var trimmedCity = city.Trim();

                                    if (!cities.Contains(trimmedCity, StringComparer.OrdinalIgnoreCase))

                                    {

                                        cities.Add(trimmedCity);

                                    }

                                }

                            }

                        }

                    }

                }

                

                System.Diagnostics.Debug.WriteLine($"Found {cities.Count} cities for state '{state}'");

                Console.WriteLine($"Found {cities.Count} cities for state '{state}'");

            }

            catch (Exception ex)

            {

                System.Diagnostics.Debug.WriteLine($"Error in GetCitiesByState for state '{state}': {ex.Message}");

                Console.WriteLine($"Error in GetCitiesByState for state '{state}': {ex.Message}");

                Console.WriteLine($"Stack trace: {ex.StackTrace}");

            }

            return cities;

        }



        public List<Location> GetPinCodesByCity(string city, string state = null)

        {

            var locations = new List<Location>();

            if (string.IsNullOrWhiteSpace(city))

            {

                return locations;

            }

            

            try

            {

                using (var connection = _dbHelper.CreateConnection())

                {

                    connection.Open();

                    using (var command = DalSpCommand.Create(connection, "sp_GetPinCodesByCity"))

                    {

                        command.Parameters.AddWithValue("p_City", city.Trim());

                        command.Parameters.AddWithValue("p_State", string.IsNullOrWhiteSpace(state) ? (object)DBNull.Value : state.Trim());



                        using (var reader = command.ExecuteReader())

                        {

                            while (reader.Read())

                            {

                                locations.Add(new Location

                                {

                                    PinCode = reader["PinCode"]?.ToString() ?? "",

                                    AreaName = reader["AreaName"]?.ToString() ?? "",

                                    City = reader["City"]?.ToString() ?? "",

                                    State = reader["State"]?.ToString() ?? ""

                                });

                            }

                        }

                    }

                }

            }

            catch (Exception ex)

            {

                System.Diagnostics.Debug.WriteLine($"Error in GetPinCodesByCity for city '{city}': {ex.Message}");

                Console.WriteLine($"Error in GetPinCodesByCity for city '{city}': {ex.Message}");

            }

            return locations;

        }



        public List<Location> SearchPinCodes(string searchTerm)

        {

            var locations = new List<Location>();

            using (var connection = _dbHelper.CreateConnection())

            {

                connection.Open();

                using (var command = DalSpCommand.Create(connection, "sp_SearchPinCodes"))

                {

                    command.Parameters.AddWithValue("p_SearchTerm", $"%{searchTerm}%");

                    using (var reader = command.ExecuteReader())

                    {

                        while (reader.Read())

                        {

                            locations.Add(new Location

                            {

                                PinCode = reader["PinCode"].ToString(),

                                AreaName = reader["AreaName"].ToString(),

                                City = reader["City"].ToString(),

                                State = reader["State"].ToString()

                            });

                        }

                    }

                }

            }

            return locations;

        }

    }

}


