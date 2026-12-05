using Microsoft.Data.SqlClient;

namespace MediCare.Data.Seeding
{
    // Helps decide whether automatic development seeding is allowed.
    // We only touch a database that is clearly local so a shared or production
    // server is never migrated or filled with demo data by accident.
    public static class SeedConnection
    {
        public static bool IsLocal(string? connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return false;
            }

            string dataSource;
            try
            {
                dataSource = new SqlConnectionStringBuilder(connectionString).DataSource;
            }
            catch
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(dataSource))
            {
                return false;
            }

            string server = dataSource.Trim().ToLowerInvariant();

            return server == "."
                || server == "(local)"
                || server == "(localdb)"
                || server == "localhost"
                || server == "127.0.0.1"
                || server == "::1"
                || server.StartsWith(@".\")
                || server.StartsWith("(local")
                || server.StartsWith("localhost")
                || server.StartsWith("127.0.0.1")
                || server.Contains(@"(localdb)")
                || server.Contains(@"\sqlexpress");
        }
    }
}
