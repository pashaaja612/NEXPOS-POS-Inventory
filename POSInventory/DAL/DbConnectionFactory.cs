using System.Configuration;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public static class DbConnectionFactory
    {
        public static MySqlConnection Create()
        {
            string cs = ConfigurationManager.ConnectionStrings["POSConnection"].ConnectionString;
            return new MySqlConnection(cs);
        }
    }
}
