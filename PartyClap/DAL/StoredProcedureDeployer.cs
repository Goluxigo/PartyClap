using System;
using System.Collections.Generic;
using System.IO;
using MySql.Data.MySqlClient;

namespace PartyClap.DAL
{
    /// <summary>
    /// Applies Database/*.sql stored procedure scripts to the configured MySQL database.
    /// </summary>
    public static class StoredProcedureDeployer
    {
        private static readonly string[] ScriptFiles =
        {
            "01_admin_location_settings.sql",
            "02_messages_notifications_reviews.sql",
            "03_state_cart.sql",
            "04_customer.sql",
            "05_vendor.sql",
            "06_activity_log.sql"
        };

        public static void Deploy(DBHelper dbHelper, string databaseFolder, Action<string> log = null)
        {
            log ??= Console.WriteLine;

            if (!Directory.Exists(databaseFolder))
            {
                log($"Stored procedure deploy skipped: folder not found ({databaseFolder}).");
                return;
            }

            using (var connection = (MySqlConnection)dbHelper.CreateConnection())
            {
                connection.Open();
                log("Deploying PartyClap stored procedures...");

                foreach (var fileName in ScriptFiles)
                {
                    var path = Path.Combine(databaseFolder, fileName);
                    if (!File.Exists(path))
                    {
                        log($"  SKIP {fileName} (file missing)");
                        continue;
                    }

                    var sql = File.ReadAllText(path);
                    var script = new MySqlScript(connection) { Query = sql };
                    script.Execute();
                    log($"  OK   {fileName}");
                }

                log("Stored procedure deployment finished.");
            }
        }

        public static string ResolveDatabaseFolder(string contentRootPath)
        {
            var candidates = new List<string>
            {
                Path.Combine(contentRootPath, "Database"),
                Path.Combine(AppContext.BaseDirectory, "Database")
            };

            foreach (var path in candidates)
            {
                if (Directory.Exists(path))
                {
                    return path;
                }
            }

            return Path.Combine(contentRootPath, "Database");
        }
    }
}
