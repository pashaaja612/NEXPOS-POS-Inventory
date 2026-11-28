using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class InventoryRepository : IReportsRepository
    {
        public DataTable GetStock()
        {
            using(var con = DbConnectionFactory.Create())
            using(var da = new MySqlDataAdapter(
                "SELECT product_code,product_name,category_name,stock_qty,min_stock,stock_status FROM vw_inventory_summary ORDER BY product_name", con))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public DataTable GetMovements()
        {
            using(var con = DbConnectionFactory.Create())
            using(var da = new MySqlDataAdapter(
                @"SELECT sm.movement_date,p.product_code,p.product_name,sm.movement_type,sm.quantity,
                         sm.stock_before,sm.stock_after,sm.reference_type,sm.notes
                  FROM stock_movements sm JOIN products p ON p.product_id=sm.product_id
                  ORDER BY sm.movement_date DESC LIMIT 300", con))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public DataTable GetSalesReport(DateTime startDate, DateTime endDate)
        {
            using(var con = DbConnectionFactory.Create())
            using(var cmd = new MySqlCommand(
                @"SELECT DATE(sale_date) AS tanggal,
                         COUNT(*) AS jumlah_transaksi,
                         SUM(total_amount) AS total_penjualan
                  FROM sales
                  WHERE sale_status IN ('COMPLETED','PARTIAL_RETURN')
                    AND sale_date >= @startDate
                    AND sale_date < @endDate
                  GROUP BY DATE(sale_date)
                  ORDER BY tanggal DESC", con))
            {
                cmd.Parameters.AddWithValue("@startDate", startDate.Date);
                cmd.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));

                using(var da = new MySqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        public DataTable GetSalesSummary(DateTime startDate, DateTime endDate)
        {
            using(var con = DbConnectionFactory.Create())
            using(var cmd = new MySqlCommand(
                @"SELECT COUNT(*) AS jumlah_transaksi,
                         COALESCE(SUM(total_amount), 0) AS total_penjualan
                  FROM sales
                  WHERE sale_status IN ('COMPLETED','PARTIAL_RETURN')
                    AND sale_date >= @startDate
                    AND sale_date < @endDate", con))
            {
                cmd.Parameters.AddWithValue("@startDate", startDate.Date);
                cmd.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));

                using(var da = new MySqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
    }
}
