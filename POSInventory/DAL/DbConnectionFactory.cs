
using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public static class DbConnectionFactory
    {
        public static MySqlConnection Create()
        {
            string localConnection =
                Environment.GetEnvironmentVariable("NEXPOS_DB_CONNECTION");

            if (!string.IsNullOrWhiteSpace(localConnection))
            {
                return new MySqlConnection(localConnection);
            }

            var config = ConfigurationManager.ConnectionStrings["POSConnection"];

            if (config == null ||
                string.IsNullOrWhiteSpace(config.ConnectionString) ||
                config.ConnectionString.Contains("GANTI_PASSWORD_SENDIRI"))
            {
                throw new InvalidOperationException(
                    "Konfigurasi database belum tersedia. " +
                    "Atur environment variable NEXPOS_DB_CONNECTION terlebih dahulu."
                );
            }

            return new MySqlConnection(config.ConnectionString);
        }
    }
}
