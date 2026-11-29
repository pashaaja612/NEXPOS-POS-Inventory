using System;
using System.Data;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class ReturnRepository : IReturnRepository
    {
        public DataTable FindSale(string invoice)
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(
                @"SELECT s.sale_id, p.product_id, p.product_code, p.product_name,
                         SUM(si.quantity) AS sold_qty,
                         MAX(si.unit_price) AS unit_price,
                         COALESCE((
                             SELECT SUM(sm.quantity)
                             FROM stock_movements sm
                             WHERE sm.reference_type = 'SALE_RETURN'
                               AND sm.reference_id = s.sale_id
                               AND sm.product_id = p.product_id
                         ), 0) AS returned_qty
                  FROM sales s
                  JOIN sale_items si ON si.sale_id = s.sale_id
                  JOIN products p ON p.product_id = si.product_id
                  WHERE s.invoice_no = @invoice
                    AND s.sale_status IN ('COMPLETED', 'PARTIAL_RETURN')
                  GROUP BY s.sale_id, p.product_id, p.product_code, p.product_name
                  ORDER BY p.product_name", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@invoice", invoice);

                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public void ReturnItem(int userId, long saleId, int productId, int quantity)
        {
            if (quantity <= 0)
                throw new Exception("Jumlah retur harus lebih dari nol.");

            using (var con = DbConnectionFactory.Create())
            {
                con.Open();

                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        string saleStatus;

                        using (var cmd = new MySqlCommand(
                            "SELECT sale_status FROM sales WHERE sale_id=@sale FOR UPDATE",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            object result = cmd.ExecuteScalar();

                            if (result == null)
                                throw new Exception("Transaksi tidak ditemukan.");

                            saleStatus = Convert.ToString(result);
                        }

                        if (saleStatus != "COMPLETED" && saleStatus != "PARTIAL_RETURN")
                            throw new Exception("Transaksi ini tidak dapat diretur.");

                        int soldQty;
                        using (var cmd = new MySqlCommand(
                            @"SELECT COALESCE(SUM(quantity),0)
                              FROM sale_items
                              WHERE sale_id=@sale AND product_id=@pid",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.Parameters.AddWithValue("@pid", productId);
                            soldQty = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        int returnedQty;
                        using (var cmd = new MySqlCommand(
                            @"SELECT COALESCE(SUM(quantity),0)
                              FROM stock_movements
                              WHERE reference_type='SALE_RETURN'
                                AND reference_id=@sale AND product_id=@pid",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.Parameters.AddWithValue("@pid", productId);
                            returnedQty = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (soldQty <= 0)
                            throw new Exception("Produk tidak ditemukan dalam transaksi.");

                        if (returnedQty + quantity > soldQty)
                            throw new Exception("Jumlah retur melebihi sisa barang.");

                        int currentStock;
                        using (var cmd = new MySqlCommand(
                            "SELECT stock_qty FROM products WHERE product_id=@pid FOR UPDATE",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@pid", productId);
                            object result = cmd.ExecuteScalar();

                            if (result == null)
                                throw new Exception("Produk tidak ditemukan.");

                            currentStock = Convert.ToInt32(result);
                        }

                        DataTable items = new DataTable();

                        using (var cmd = new MySqlCommand(
                            @"SELECT sale_item_id, quantity, line_total
                              FROM sale_items
                              WHERE sale_id=@sale AND product_id=@pid
                              ORDER BY sale_item_id",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.Parameters.AddWithValue("@pid", productId);

                            using (var da = new MySqlDataAdapter(cmd))
                                da.Fill(items);
                        }

                        int historicalRemaining = returnedQty;
                        int newRemaining = quantity;
                        decimal totalRefund = 0;

                        var allocations = new List<Tuple<long, int, decimal, decimal>>();

                        foreach (DataRow row in items.Rows)
                        {
                            int originalQty = Convert.ToInt32(row["quantity"]);
                            decimal lineTotal = Convert.ToDecimal(row["line_total"]);
                            long saleItemId = Convert.ToInt64(row["sale_item_id"]);

                            int historicalForLine = Math.Min(historicalRemaining, originalQty);
                            historicalRemaining -= historicalForLine;

                            int available = originalQty - historicalForLine;
                            int allocated = Math.Min(newRemaining, available);

                            if (allocated <= 0)
                                continue;

                            decimal refundBefore = Decimal.Round(
                                lineTotal * historicalForLine / originalQty,
                                2, MidpointRounding.AwayFromZero);

                            decimal refundAfter = Decimal.Round(
                                lineTotal * (historicalForLine + allocated) / originalQty,
                                2, MidpointRounding.AwayFromZero);

                            decimal lineRefund = refundAfter - refundBefore;
                            decimal unitRefund = Decimal.Round(
                                lineRefund / allocated, 2,
                                MidpointRounding.AwayFromZero);

                            allocations.Add(Tuple.Create(
                                saleItemId, allocated, unitRefund, lineRefund));

                            totalRefund += lineRefund;
                            newRemaining -= allocated;

                            if (newRemaining == 0)
                                break;
                        }

                        if (newRemaining > 0)
                            throw new Exception("Detail barang retur tidak dapat dialokasikan.");

                        using (var cmd = new MySqlCommand(
                            @"INSERT INTO sales_returns
                              (return_no, sale_id, user_id, total_refund, notes)
                              VALUES (@no, @sale, @uid, @total, 'Retur penjualan')",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue(
                                "@no", "RET-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper());
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.Parameters.AddWithValue("@uid", userId);
                            cmd.Parameters.AddWithValue("@total", totalRefund);
                            cmd.ExecuteNonQuery();
                        }

                        long returnId;
                        using (var cmd = new MySqlCommand(
                            "SELECT LAST_INSERT_ID()", con, tx))
                        {
                            returnId = Convert.ToInt64(cmd.ExecuteScalar());
                        }

                        foreach (var item in allocations)
                        {
                            using (var cmd = new MySqlCommand(
                                @"INSERT INTO sales_return_items
                                  (return_id, sale_item_id, product_id, quantity,
                                   unit_refund, line_refund)
                                  VALUES (@rid, @sid, @pid, @qty, @unit, @line)",
                                con, tx))
                            {
                                cmd.Parameters.AddWithValue("@rid", returnId);
                                cmd.Parameters.AddWithValue("@sid", item.Item1);
                                cmd.Parameters.AddWithValue("@pid", productId);
                                cmd.Parameters.AddWithValue("@qty", item.Item2);
                                cmd.Parameters.AddWithValue("@unit", item.Item3);
                                cmd.Parameters.AddWithValue("@line", item.Item4);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        using (var cmd = new MySqlCommand(
                            "UPDATE products SET stock_qty=stock_qty+@qty WHERE product_id=@pid",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@qty", quantity);
                            cmd.Parameters.AddWithValue("@pid", productId);
                            cmd.ExecuteNonQuery();
                        }

                        using (var cmd = new MySqlCommand(
                            @"INSERT INTO stock_movements
                              (product_id,user_id,movement_type,reference_type,
                               reference_id,quantity,stock_before,stock_after,notes)
                              VALUES (@pid,@uid,'RETURN_IN','SALE_RETURN',
                                      @sale,@qty,@before,@after,'Retur penjualan')",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@pid", productId);
                            cmd.Parameters.AddWithValue("@uid", userId);
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.Parameters.AddWithValue("@qty", quantity);
                            cmd.Parameters.AddWithValue("@before", currentStock);
                            cmd.Parameters.AddWithValue("@after", currentStock + quantity);
                            cmd.ExecuteNonQuery();
                        }

                        using (var cmd = new MySqlCommand(
                            @"UPDATE sales
                              SET sale_status = CASE
                                WHEN (
                                    SELECT COALESCE(SUM(quantity),0)
                                    FROM stock_movements
                                    WHERE reference_type='SALE_RETURN'
                                      AND reference_id=@sale
                                ) >= (
                                    SELECT COALESCE(SUM(quantity),0)
                                    FROM sale_items WHERE sale_id=@sale
                                )
                                THEN 'RETURNED'
                                ELSE 'PARTIAL_RETURN'
                              END
                              WHERE sale_id=@sale",
                            con, tx))
                        {
                            cmd.Parameters.AddWithValue("@sale", saleId);
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
