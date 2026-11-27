
using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace POSInventory.DAL
{
    public class ProductRepository : IProductRepository
    {
        public DataTable GetAll(string keyword)
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(
                @"SELECT p.product_id,p.product_code,p.product_name,c.category_name,
                         p.purchase_price,p.selling_price,p.stock_qty,p.min_stock,p.barcode
                  FROM products p JOIN categories c ON c.category_id=p.category_id
                  WHERE p.is_active=1 AND (p.product_code LIKE @q OR p.product_name LIKE @q OR p.barcode LIKE @q)
                  ORDER BY p.product_name", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@q", "%" + (keyword ?? "") + "%");
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public DataTable GetCategories()
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(
                "SELECT category_id,category_name FROM categories ORDER BY category_name", con))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        // Mengecek apakah kode produk sudah digunakan
        public bool IsProductCodeExists(string code, int excludeId = 0)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                @"SELECT COUNT(*) FROM products
                  WHERE product_code = @code
                  AND product_id <> @id", con))
            {
                cmd.Parameters.AddWithValue("@code", code);
                cmd.Parameters.AddWithValue("@id", excludeId);

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // Mengecek apakah barcode sudah digunakan
        public bool IsBarcodeExists(string barcode, int excludeId = 0)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return false;

            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                @"SELECT COUNT(*) FROM products
                  WHERE barcode = @barcode
                  AND product_id <> @id", con))
            {
                cmd.Parameters.AddWithValue("@barcode", barcode);
                cmd.Parameters.AddWithValue("@id", excludeId);

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public void Insert(
            string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock)
        {
            Execute(
                @"INSERT INTO products(category_id,product_code,barcode,product_name,
                  purchase_price,selling_price,stock_qty,min_stock)
                  VALUES(@cat,@code,@barcode,@name,@buy,@sell,@stock,@min)",
                code, barcode, name, categoryId, buy, sell, stock, minStock, false);
        }

        public void Update(
            int id, string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock)
        {
            Execute(
                @"UPDATE products SET category_id=@cat,product_code=@code,
                  barcode=@barcode,product_name=@name,
                  purchase_price=@buy,selling_price=@sell,
                  stock_qty=@stock,min_stock=@min
                  WHERE product_id=@id",
                code, barcode, name, categoryId, buy, sell, stock, minStock, true, id);
        }

        public void Deactivate(int id)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(
                "UPDATE products SET is_active=0 WHERE product_id=@id", con))
            {
                cmd.Parameters.AddWithValue("@id", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private void Execute(
            string sql, string code, string barcode, string name,
            int cat, decimal buy, decimal sell,
            int stock, int min, bool update, int id = 0)
        {
            using (var con = DbConnectionFactory.Create())
            using (var cmd = new MySqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@cat", cat);
                cmd.Parameters.AddWithValue("@code", code);
                cmd.Parameters.AddWithValue("@barcode",
                    string.IsNullOrWhiteSpace(barcode)
                        ? (object)DBNull.Value
                        : barcode);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@buy", buy);
                cmd.Parameters.AddWithValue("@sell", sell);
                cmd.Parameters.AddWithValue("@stock", stock);
                cmd.Parameters.AddWithValue("@min", min);

                if (update)
                    cmd.Parameters.AddWithValue("@id", id);

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
