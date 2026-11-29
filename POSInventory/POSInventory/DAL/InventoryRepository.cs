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
                @"SELECT
                    DATE(s.sale_date) AS tanggal,
                    COUNT(*) AS jumlah_transaksi,
                    SUM(s.total_amount) AS total_penjualan_kotor,
                    SUM(COALESCE(r.total_refund, 0)) AS total_retur,
                    SUM(s.total_amount - COALESCE(r.total_refund, 0))
                        AS total_penjualan
                  FROM sales s
                  LEFT JOIN (
                      SELECT sale_id, SUM(total_refund) AS total_refund
                      FROM sales_returns
                      GROUP BY sale_id
                  ) r ON r.sale_id = s.sale_id
                  WHERE s.sale_status IN
                      ('COMPLETED', 'PARTIAL_RETURN', 'RETURNED')
                    AND s.sale_date >= @startDate
                    AND s.sale_date < @endDate
                  GROUP BY DATE(s.sale_date)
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
                @"SELECT
                    COUNT(*) AS jumlah_transaksi,
                    COALESCE(SUM(s.total_amount), 0) AS total_penjualan_kotor,
                    COALESCE(SUM(r.total_refund), 0) AS total_retur,
                    COALESCE(
                        SUM(s.total_amount - COALESCE(r.total_refund, 0)), 0
                    ) AS total_penjualan
                  FROM sales s
                  LEFT JOIN (
                      SELECT sale_id, SUM(total_refund) AS total_refund
                      FROM sales_returns
                      GROUP BY sale_id
                  ) r ON r.sale_id = s.sale_id
                  WHERE s.sale_status IN
                      ('COMPLETED', 'PARTIAL_RETURN', 'RETURNED')
                    AND s.sale_date >= @startDate
                    AND s.sale_date < @endDate", con))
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
