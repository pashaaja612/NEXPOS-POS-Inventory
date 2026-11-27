using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class InventoryRepository
    {
        public DataTable GetStock()
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter("SELECT product_code,product_name,category_name,stock_qty,min_stock,stock_status FROM vw_inventory_summary ORDER BY product_name",con))
            { DataTable dt=new DataTable(); da.Fill(dt); return dt; }
        }

        public DataTable GetMovements()
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter(
                @"SELECT sm.movement_date,p.product_code,p.product_name,sm.movement_type,sm.quantity,
                         sm.stock_before,sm.stock_after,sm.reference_type,sm.notes
                  FROM stock_movements sm JOIN products p ON p.product_id=sm.product_id
                  ORDER BY sm.movement_date DESC LIMIT 300",con))
            { DataTable dt=new DataTable(); da.Fill(dt); return dt; }
        }

        public DataTable GetSalesReport()
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter(
                @"SELECT DATE(sale_date) AS tanggal,COUNT(*) AS jumlah_transaksi,
                         SUM(total_amount) AS total_penjualan
                  FROM sales WHERE sale_status='COMPLETED'
                  GROUP BY DATE(sale_date) ORDER BY tanggal DESC LIMIT 31",con))
            { DataTable dt=new DataTable(); da.Fill(dt); return dt; }
        }
    }
}
