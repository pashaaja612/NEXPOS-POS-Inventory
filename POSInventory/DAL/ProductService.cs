
using System;
using System.Data;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class ProductService
    {
        private readonly IProductRepository repo;

        public ProductService()
        {
            repo = new ProductRepository();
        }

        public ProductService(IProductRepository repository)
        {
            repo = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public DataTable GetProducts(string keyword = "")
        {
            return repo.GetAll(keyword);
        }

        public DataTable GetCategories()
        {
            return repo.GetCategories();
        }

        public string SaveProduct(
            int id,
            string code,
            string barcode,
            string name,
            int categoryId,
            decimal buy,
            decimal sell,
            int stock,
            int minStock)
        {
            code = (code ?? "").Trim();
            barcode = (barcode ?? "").Trim();
            name = (name ?? "").Trim();

            if (string.IsNullOrWhiteSpace(code))
                return "Kode produk wajib diisi.";

            if (string.IsNullOrWhiteSpace(name))
                return "Nama produk wajib diisi.";

            if (categoryId <= 0)
                return "Kategori produk belum dipilih.";

            if (buy < 0 || sell < 0)
                return "Harga tidak boleh negatif.";

            if (stock < 0 || minStock < 0)
                return "Stok tidak boleh negatif.";

            if (sell < buy)
                return "Harga jual tidak boleh lebih kecil dari harga beli.";

            // Cek duplikasi kode produk
            if (repo.IsProductCodeExists(code, id))
                return "Kode produk sudah digunakan.";

            // Cek duplikasi barcode jika diisi
            if (!string.IsNullOrWhiteSpace(barcode) &&
                repo.IsBarcodeExists(barcode, id))
                return "Barcode sudah digunakan.";

            if (id <= 0)
            {
                repo.Insert(
                    code, barcode, name,
                    categoryId, buy, sell, stock, minStock
                );

                return "Produk berhasil ditambahkan.";
            }

            repo.Update(
                id, code, barcode, name,
                categoryId, buy, sell, stock, minStock
            );

            return "Produk berhasil diperbarui.";
        }

        public string DeactivateProduct(int id)
        {
            if (id <= 0)
                return "ID produk tidak valid.";

            repo.Deactivate(id);

            return "Produk berhasil dinonaktifkan.";
        }
    }
}
