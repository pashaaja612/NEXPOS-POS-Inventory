
using System;
using System.Data;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class SalesService
    {
        private readonly ISalesRepository repo;

        public SalesService(ISalesRepository repo)
        {
            this.repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public string ValidateCheckout(
            int userId,
            decimal paid,
            DataTable cart)
        {
            if (userId <= 0)
                return "ID pengguna tidak valid.";

            if (cart == null || cart.Rows.Count == 0)
                return "Keranjang masih kosong.";

            decimal total = 0;

            foreach (DataRow row in cart.Rows)
            {
                int quantity;
                decimal price;

                if (!int.TryParse(Convert.ToString(row["quantity"]), out quantity)
                    || quantity <= 0)
                    return "Jumlah produk harus lebih dari nol.";

                if (!decimal.TryParse(Convert.ToString(row["unit_price"]), out price)
                    || price < 0)
                    return "Harga produk tidak valid.";

                try
                {
                    total += price * quantity;
                }
                catch (OverflowException)
                {
                    return "Total transaksi melebihi batas.";
                }
            }

            if (paid < 0)
                return "Pembayaran tidak boleh negatif.";

            if (paid < total)
                return "Uang pembayaran kurang dari total.";

            return null;
        }

        public string Checkout(
            int userId,
            decimal paid,
            DataTable cart)
        {
            string validation = ValidateCheckout(userId, paid, cart);

            if (validation != null)
                throw new ArgumentException(validation);

            return repo.Checkout(userId, "CASH", paid, cart);
        }
    }
}
