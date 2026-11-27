using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class SalesRepository
    {
        public DataTable SearchProducts(string keyword)
        {
            using (var con=DbConnectionFactory.Create())
            using (var da=new MySqlDataAdapter(
                @"SELECT product_id,product_code,product_name,selling_price,stock_qty
                  FROM products WHERE is_active=1 AND (product_code LIKE @q OR product_name LIKE @q)
                  ORDER BY product_name LIMIT 100",con))
            {
                da.SelectCommand.Parameters.AddWithValue("@q","%"+(keyword??"")+"%");
                DataTable dt=new DataTable(); da.Fill(dt); return dt;
            }
        }

        public string Checkout(int userId, string paymentMethod, decimal paid, DataTable cart)
        {
            if(cart.Rows.Count==0) throw new Exception("Keranjang masih kosong.");
            using(var con=DbConnectionFactory.Create())
            {
                con.Open();
                using(var tx=con.BeginTransaction())
                {
                    try
                    {
                        decimal subtotal=0;
                        foreach(DataRow row in cart.Rows)
                            subtotal += Convert.ToDecimal(row["unit_price"])*Convert.ToInt32(row["quantity"]);
                        if(paid<subtotal) throw new Exception("Uang pembayaran kurang dari total.");
                        string invoice="INV-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        long saleId;
                        using(var cmd=new MySqlCommand(
                            @"INSERT INTO sales(invoice_no,customer_id,user_id,subtotal,discount_amount,tax_amount,total_amount,paid_amount,change_amount,payment_method)
                              VALUES(@inv,NULL,@uid,@sub,0,0,@total,@paid,@change,@method); SELECT LAST_INSERT_ID();",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@inv",invoice); cmd.Parameters.AddWithValue("@uid",userId);
                            cmd.Parameters.AddWithValue("@sub",subtotal); cmd.Parameters.AddWithValue("@total",subtotal);
                            cmd.Parameters.AddWithValue("@paid",paid); cmd.Parameters.AddWithValue("@change",paid-subtotal);
                            cmd.Parameters.AddWithValue("@method",paymentMethod);
                            saleId=Convert.ToInt64(cmd.ExecuteScalar());
                        }

                        foreach(DataRow row in cart.Rows)
                        {
                            int productId=Convert.ToInt32(row["product_id"]);
                            int qty=Convert.ToInt32(row["quantity"]);
                            decimal price=Convert.ToDecimal(row["unit_price"]);
                            int stock;
                            using(var cmd=new MySqlCommand("SELECT stock_qty FROM products WHERE product_id=@id AND is_active=1 FOR UPDATE",con,tx))
                            {
                                cmd.Parameters.AddWithValue("@id",productId);
                                object value=cmd.ExecuteScalar();
                                if(value==null) throw new Exception("Produk tidak ditemukan.");
                                stock=Convert.ToInt32(value);
                            }
                            if(stock<qty) throw new Exception("Stok tidak cukup untuk "+Convert.ToString(row["product_name"])+". Stok tersedia: "+stock);
                            using(var cmd=new MySqlCommand(
                                "INSERT INTO sale_items(sale_id,product_id,quantity,unit_price,discount_amount,line_total) VALUES(@sid,@pid,@qty,@price,0,@line)",con,tx))
                            {
                                cmd.Parameters.AddWithValue("@sid",saleId); cmd.Parameters.AddWithValue("@pid",productId);
                                cmd.Parameters.AddWithValue("@qty",qty); cmd.Parameters.AddWithValue("@price",price);
                                cmd.Parameters.AddWithValue("@line",price*qty); cmd.ExecuteNonQuery();
                            }
                            using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty-@qty WHERE product_id=@id",con,tx))
                            {
                                cmd.Parameters.AddWithValue("@qty",qty); cmd.Parameters.AddWithValue("@id",productId); cmd.ExecuteNonQuery();
                            }
                            using(var cmd=new MySqlCommand(
                                @"INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes)
                                  VALUES(@pid,@uid,'OUT','SALE',@ref,@qty,@before,@after,@notes)",con,tx))
                            {
                                cmd.Parameters.AddWithValue("@pid",productId); cmd.Parameters.AddWithValue("@uid",userId);
                                cmd.Parameters.AddWithValue("@ref",saleId); cmd.Parameters.AddWithValue("@qty",qty);
                                cmd.Parameters.AddWithValue("@before",stock); cmd.Parameters.AddWithValue("@after",stock-qty);
                                cmd.Parameters.AddWithValue("@notes","Penjualan "+invoice); cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return invoice;
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }
    }
}
