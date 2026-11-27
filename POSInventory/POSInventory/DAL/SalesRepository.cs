
using System;
using System.Data;
using System.Collections.Generic;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class SalesRepository : ISalesRepository
    {
        public DataTable SearchProducts(string keyword)
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(
                @"SELECT product_id, product_code, product_name,
                         selling_price, stock_qty
                  FROM products
                  WHERE is_active = 1
                    AND (product_code LIKE @q OR product_name LIKE @q)
                  ORDER BY product_name
                  LIMIT 100", con))
            {
                da.SelectCommand.Parameters.AddWithValue(
                    "@q", "%" + (keyword ?? "") + "%");

                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public string Checkout(
            int userId,
            string paymentMethod,
            decimal paid,
            DataTable cart)
        {
            if (userId <= 0)
                throw new Exception("ID pengguna tidak valid.");

            if (cart == null || cart.Rows.Count == 0)
                throw new Exception("Keranjang masih kosong.");

            if (paid < 0)
                throw new Exception("Pembayaran tidak boleh negatif.");

            if (paymentMethod != "CASH" &&
                paymentMethod != "TRANSFER" &&
                paymentMethod != "QRIS" &&
                paymentMethod != "DEBIT")
                throw new Exception("Metode pembayaran tidak valid.");

            Dictionary<int, int> quantities =
                new Dictionary<int, int>();

            foreach (DataRow row in cart.Rows)
            {
                int productId = Convert.ToInt32(row["product_id"]);
                int quantity = Convert.ToInt32(row["quantity"]);

                if (productId <= 0)
                    throw new Exception("ID produk tidak valid.");

                if (quantity <= 0)
                    throw new Exception("Jumlah produk harus lebih dari nol.");

                if (quantities.ContainsKey(productId))
                    quantities[productId] = checked(
                        quantities[productId] + quantity);
                else
                    quantities.Add(productId, quantity);
            }

            using (var con = DbConnectionFactory.Create())
            {
                con.Open();

                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        decimal subtotal = 0;

                        Dictionary<int, SaleItem> items =
                            new Dictionary<int, SaleItem>();

                        List<int> productIds =
                            new List<int>(quantities.Keys);

                        productIds.Sort();

                        // Lock dan ambil harga serta stok terbaru.
                        foreach (int productId in productIds)
                        {
                            using (var cmd = new MySqlCommand(
                                @"SELECT product_code, product_name,
                                         selling_price, stock_qty
                                  FROM products
                                  WHERE product_id = @id
                                    AND is_active = 1
                                  FOR UPDATE", con, tx))
                            {
                                cmd.Parameters.AddWithValue("@id", productId);

                                using (var reader = cmd.ExecuteReader())
                                {
                                    if (!reader.Read())
                                        throw new Exception(
                                            "Produk tidak ditemukan atau sudah nonaktif.");

                                    SaleItem item = new SaleItem();
                                    item.ProductId = productId;
                                    item.ProductCode =
                                        reader.GetString("product_code");
                                    item.ProductName =
                                        reader.GetString("product_name");
                                    item.Price =
                                        reader.GetDecimal("selling_price");
                                    item.Stock =
                                        reader.GetInt32("stock_qty");
                                    item.Quantity = quantities[productId];

                                    if (item.Price < 0)
                                        throw new Exception(
                                            "Harga produk tidak valid.");

                                    if (item.Stock < item.Quantity)
                                        throw new Exception(
                                            "Stok tidak cukup untuk " +
                                            item.ProductName +
                                            ". Stok tersedia: " + item.Stock);

                                    item.LineTotal = checked(
                                        item.Price * item.Quantity);

                                    subtotal = checked(
                                        subtotal + item.LineTotal);

                                    items.Add(productId, item);
                                }
                            }
                        }

                        if (paid < subtotal)
                            throw new Exception(
                                "Uang pembayaran kurang dari total.");

                        string invoice =
                            "INV-" +
                            DateTime.Now.ToString("yyyyMMddHHmmssfff") +
                            "-" +
                            Guid.NewGuid().ToString("N").Substring(0, 8);

                        long saleId;

                        using (var cmd = new MySqlCommand(
                            @"INSERT INTO sales
                              (invoice_no, customer_id, user_id,
                               subtotal, discount_amount, tax_amount,
                               total_amount, paid_amount, change_amount,
                               payment_method)
                              VALUES
                              (@inv, NULL, @uid,
                               @sub, 0, 0, @total, @paid, @change, @method);
                              SELECT LAST_INSERT_ID();", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@inv", invoice);
                            cmd.Parameters.AddWithValue("@uid", userId);
                            cmd.Parameters.AddWithValue("@sub", subtotal);
                            cmd.Parameters.AddWithValue("@total", subtotal);
                            cmd.Parameters.AddWithValue("@paid", paid);
                            cmd.Parameters.AddWithValue(
                                "@change", paid - subtotal);
                            cmd.Parameters.AddWithValue(
                                "@method", paymentMethod);

                            saleId = Convert.ToInt64(cmd.ExecuteScalar());
                        }

                        foreach (int productId in productIds)
                        {
                            SaleItem item = items[productId];

                            using (var cmd = new MySqlCommand(
                                @"INSERT INTO sale_items
                                  (sale_id, product_id, quantity,
                                   unit_price, discount_amount, line_total)
                                  VALUES
                                  (@sid, @pid, @qty, @price, 0, @line)",
                                con, tx))
                            {
                                cmd.Parameters.AddWithValue("@sid", saleId);
                                cmd.Parameters.AddWithValue("@pid", productId);
                                cmd.Parameters.AddWithValue(
                                    "@qty", item.Quantity);
                                cmd.Parameters.AddWithValue(
                                    "@price", item.Price);
                                cmd.Parameters.AddWithValue(
                                    "@line", item.LineTotal);

                                cmd.ExecuteNonQuery();
                            }

                            using (var cmd = new MySqlCommand(
                                @"UPDATE products
                                  SET stock_qty = stock_qty - @qty
                                  WHERE product_id = @id
                                    AND is_active = 1
                                    AND stock_qty >= @qty", con, tx))
                            {
                                cmd.Parameters.AddWithValue(
                                    "@qty", item.Quantity);
                                cmd.Parameters.AddWithValue("@id", productId);

                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new Exception(
                                        "Gagal memperbarui stok produk.");
                            }

                            using (var cmd = new MySqlCommand(
                                @"INSERT INTO stock_movements
                                  (product_id, user_id, movement_type,
                                   reference_type, reference_id,
                                   quantity, stock_before, stock_after, notes)
                                  VALUES
                                  (@pid, @uid, 'OUT', 'SALE', @ref,
                                   @qty, @before, @after, @notes)",
                                con, tx))
                            {
                                cmd.Parameters.AddWithValue("@pid", productId);
                                cmd.Parameters.AddWithValue("@uid", userId);
                                cmd.Parameters.AddWithValue("@ref", saleId);
                                cmd.Parameters.AddWithValue(
                                    "@qty", item.Quantity);
                                cmd.Parameters.AddWithValue(
                                    "@before", item.Stock);
                                cmd.Parameters.AddWithValue(
                                    "@after", item.Stock - item.Quantity);
                                cmd.Parameters.AddWithValue(
                                    "@notes", "Penjualan " + invoice);

                                cmd.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        return invoice;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private class SaleItem
        {
            public int ProductId;
            public string ProductCode;
            public string ProductName;
            public int Quantity;
            public int Stock;
            public decimal Price;
            public decimal LineTotal;
        }
    }
}
