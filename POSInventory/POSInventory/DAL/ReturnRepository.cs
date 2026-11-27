using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class ReturnRepository
    {
        public DataTable FindSale(string invoice)
        {
            using(var con=DbConnectionFactory.Create())
            using(var da=new MySqlDataAdapter(
                @"SELECT si.sale_item_id,si.sale_id,p.product_id,p.product_code,p.product_name,
                         si.quantity AS sold_qty,si.unit_price,
                         COALESCE((SELECT SUM(sm.quantity) FROM stock_movements sm
                           WHERE sm.reference_type='SALE_RETURN' AND sm.reference_id=si.sale_id
                           AND sm.product_id=p.product_id),0) AS returned_qty
                  FROM sales s JOIN sale_items si ON si.sale_id=s.sale_id
                  JOIN products p ON p.product_id=si.product_id
                  WHERE s.invoice_no=@invoice AND s.sale_status IN ('COMPLETED','PARTIAL_RETURN')
                  ORDER BY p.product_name",con))
            {
                da.SelectCommand.Parameters.AddWithValue("@invoice",invoice);
                DataTable dt=new DataTable(); da.Fill(dt); return dt;
            }
        }

        public void ReturnItem(int userId,long saleId,int productId,int quantity,int soldQty,int returnedQty)
        {
            if(quantity<=0 || returnedQty+quantity>soldQty)
                throw new Exception("Jumlah retur melebihi sisa barang yang dapat diretur.");
            using(var con=DbConnectionFactory.Create())
            using(var tx=con.BeginTransaction())
            {
                try
                {
                    int currentStock;
                    using(var cmd=new MySqlCommand("SELECT stock_qty FROM products WHERE product_id=@id FOR UPDATE",con,tx))
                    {
                        cmd.Parameters.AddWithValue("@id",productId); currentStock=Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty+@qty WHERE product_id=@id",con,tx))
                    {cmd.Parameters.AddWithValue("@qty",quantity);cmd.Parameters.AddWithValue("@id",productId);cmd.ExecuteNonQuery();}
                    using(var cmd=new MySqlCommand(
                        @"INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes)
                          VALUES(@pid,@uid,'RETURN_IN','SALE_RETURN',@sale,@qty,@before,@after,'Retur penjualan')",con,tx))
                    {
                        cmd.Parameters.AddWithValue("@pid",productId);cmd.Parameters.AddWithValue("@uid",userId);
                        cmd.Parameters.AddWithValue("@sale",saleId);cmd.Parameters.AddWithValue("@qty",quantity);
                        cmd.Parameters.AddWithValue("@before",currentStock);cmd.Parameters.AddWithValue("@after",currentStock+quantity);cmd.ExecuteNonQuery();
                    }
                    using(var cmd=new MySqlCommand(
                        @"UPDATE sales SET sale_status=CASE
                          WHEN (SELECT COALESCE(SUM(quantity),0) FROM stock_movements WHERE reference_type='SALE_RETURN' AND reference_id=@sale)
                               >= (SELECT COALESCE(SUM(quantity),0) FROM sale_items WHERE sale_id=@sale)
                          THEN 'RETURNED' ELSE 'PARTIAL_RETURN' END
                          WHERE sale_id=@sale",con,tx))
                    {cmd.Parameters.AddWithValue("@sale",saleId);cmd.ExecuteNonQuery();}
                    tx.Commit();
                }
                catch{tx.Rollback();throw;}
            }
        }
    }
}
