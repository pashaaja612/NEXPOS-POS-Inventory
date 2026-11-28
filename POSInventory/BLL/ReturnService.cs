using System;
using System.Data;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class ReturnService
    {
        private readonly IReturnRepository repo;

        public ReturnService()
        {
            repo = new ReturnRepository();
        }

        public ReturnService(IReturnRepository repository)
        {
            repo = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public DataTable FindSale(string invoice)
        {
            if (string.IsNullOrWhiteSpace(invoice))
                throw new ArgumentException("Nomor invoice harus diisi.");

            return repo.FindSale(invoice.Trim());
        }

        public string ReturnItem(int userId, long saleId, int productId, int quantity)
        {
            if (userId <= 0)
                return "ID pengguna tidak valid.";

            if (saleId <= 0)
                return "ID transaksi tidak valid.";

            if (productId <= 0)
                return "ID produk tidak valid.";

            if (quantity <= 0)
                return "Jumlah retur harus lebih dari nol.";

            repo.ReturnItem(userId, saleId, productId, quantity);

            return "Retur berhasil dicatat dan stok diperbarui.";
        }
    }
}
