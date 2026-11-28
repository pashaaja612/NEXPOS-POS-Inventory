
using System;
using System.Data;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class PurchaseService
    {
        private readonly IPurchaseRepository repo;

        public PurchaseService()
        {
            repo = new PurchaseRepository();
        }

        public PurchaseService(IPurchaseRepository repository)
        {
            repo = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public DataTable GetSuppliers()
        {
            return repo.GetSuppliers();
        }

        public DataTable GetProducts()
        {
            return repo.GetProducts();
        }

        public string ReceivePurchase(int userId, int supplierId, DataTable items)
        {
            string error = ValidatePurchase(userId, supplierId, items);

            if (error != null)
                return error;

            repo.ReceivePurchase(userId, supplierId, items);

            return "Pembelian berhasil dicatat dan stok diperbarui.";
        }

        public string ValidatePurchase(int userId, int supplierId, DataTable items)
        {
            if (userId <= 0)
                return "ID pengguna tidak valid.";

            if (supplierId <= 0)
                return "Supplier belum dipilih.";

            if (items == null)
                return "Keranjang pembelian masih kosong.";

            if (!items.Columns.Contains("product_id") ||
                !items.Columns.Contains("quantity") ||
                !items.Columns.Contains("unit_cost"))
                return "Struktur data pembelian tidak valid.";

            if (items.Rows.Count == 0)
                return "Keranjang pembelian masih kosong.";

            var productIds = new System.Collections.Generic.HashSet<int>();

            foreach (DataRow row in items.Rows)
            {
                try
                {
                    int productId = Convert.ToInt32(row["product_id"]);
                    int quantity = Convert.ToInt32(row["quantity"]);
                    decimal unitCost = Convert.ToDecimal(row["unit_cost"]);

                    if (productId <= 0)
                        return "ID produk tidak valid.";

                    if (!productIds.Add(productId))
                        return "Produk yang sama tidak boleh dimasukkan dua kali.";

                    if (quantity <= 0)
                        return "Jumlah pembelian harus lebih dari nol.";

                    if (unitCost < 0)
                        return "Harga beli tidak boleh negatif.";

                    if (quantity * unitCost > 999999999999.99m)
                        return "Total pembelian melebihi batas maksimum.";
                }
                catch
                {
                    return "Data produk, jumlah, atau harga beli tidak valid.";
                }
            }

            return null;
        }
    }
}
