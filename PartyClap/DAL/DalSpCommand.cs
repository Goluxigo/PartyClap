using System.Data;
using MySql.Data.MySqlClient;

namespace PartyClap.DAL
{
    /// <summary>
    /// Factory for MySQL stored-procedure commands (CommandType.StoredProcedure).
    /// </summary>
    internal static class DalSpCommand
    {
        public static MySqlCommand Create(IDbConnection connection, string procedureName)
        {
            var command = (MySqlCommand)connection.CreateCommand();
            command.CommandText = procedureName;
            command.CommandType = CommandType.StoredProcedure;
            return command;
        }
    }
}
