using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class PurchaseRepository
    {
        public DataTable GetSuppliers()
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter("SELECT supplier_id,supplier_name FROM suppliers ORDER BY supplier_name",con))
            { DataTable dt=new DataTable(); da.Fill(dt); return dt; }
        }

        public DataTable GetProducts()
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter("SELECT product_id,product_name,purchase_price,stock_qty FROM products WHERE is_active=1 ORDER BY product_name",con))
            { DataTable dt=new DataTable(); da.Fill(dt); return dt; }
        }

        public void ReceivePurchase(int userId,int supplierId,int productId,int quantity,decimal unitCost)
        {
            if(quantity<=0 || unitCost<0) throw new Exception("Jumlah dan harga beli tidak valid.");
            using(var con=DbConnectionFactory.Create())
            {
                con.Open();
                using(var tx=con.BeginTransaction())
                {
                    try
                    {
                        string purchaseNo="PUR-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
                        long purchaseId;
                        using(var cmd=new MySqlCommand(
                            @"INSERT INTO purchases(purchase_no,supplier_id,user_id,total_amount,purchase_status)
                              VALUES(@no,@supplier,@user,@total,'ORDERED'); SELECT LAST_INSERT_ID();",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@no",purchaseNo); cmd.Parameters.AddWithValue("@supplier",supplierId);
                            cmd.Parameters.AddWithValue("@user",userId); cmd.Parameters.AddWithValue("@total",quantity*unitCost);
                            purchaseId=Convert.ToInt64(cmd.ExecuteScalar());
                        }
                        using(var cmd=new MySqlCommand(
                            "INSERT INTO purchase_items(purchase_id,product_id,quantity,unit_cost,line_total) VALUES(@purchase,@product,@qty,@cost,@total)",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@purchase",purchaseId); cmd.Parameters.AddWithValue("@product",productId);
                            cmd.Parameters.AddWithValue("@qty",quantity); cmd.Parameters.AddWithValue("@cost",unitCost);
                            cmd.Parameters.AddWithValue("@total",quantity*unitCost); cmd.ExecuteNonQuery();
                        }
                        int stockBefore;
                        using(var cmd=new MySqlCommand("SELECT stock_qty FROM products WHERE product_id=@id FOR UPDATE",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@id",productId); stockBefore=Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty+@qty,purchase_price=@cost WHERE product_id=@id",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@qty",quantity); cmd.Parameters.AddWithValue("@cost",unitCost);
                            cmd.Parameters.AddWithValue("@id",productId); cmd.ExecuteNonQuery();
                        }
                        using(var cmd=new MySqlCommand(
                            @"INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes)
                              VALUES(@pid,@uid,'IN','PURCHASE',@ref,@qty,@before,@after,@notes)",con,tx))
                        {
                            cmd.Parameters.AddWithValue("@pid",productId); cmd.Parameters.AddWithValue("@uid",userId);
                            cmd.Parameters.AddWithValue("@ref",purchaseId); cmd.Parameters.AddWithValue("@qty",quantity);
                            cmd.Parameters.AddWithValue("@before",stockBefore); cmd.Parameters.AddWithValue("@after",stockBefore+quantity);
                            cmd.Parameters.AddWithValue("@notes","Penerimaan "+purchaseNo); cmd.ExecuteNonQuery();
                        }
                        using(var cmd=new MySqlCommand("UPDATE purchases SET purchase_status='RECEIVED',received_date=NOW() WHERE purchase_id=@id",con,tx))
                        { cmd.Parameters.AddWithValue("@id",purchaseId); cmd.ExecuteNonQuery(); }
                        tx.Commit();
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }
    }
}
