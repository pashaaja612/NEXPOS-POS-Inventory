
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using POSInventory.BLL;
using POSInventory.DAL;

namespace POSInventory.Tests
{
    [TestClass]
    public class SalesServiceTests
    {
        private FakeSalesRepository fakeRepo;
        private SalesService service;

        [TestInitialize]
        public void Setup()
        {
            fakeRepo = new FakeSalesRepository();
            service = new SalesService(fakeRepo);
        }

        private DataTable CreateCart(int quantity, decimal price)
        {
            DataTable cart = new DataTable();
            cart.Columns.Add("product_id", typeof(int));
            cart.Columns.Add("product_code", typeof(string));
            cart.Columns.Add("product_name", typeof(string));
            cart.Columns.Add("quantity", typeof(int));
            cart.Columns.Add("unit_price", typeof(decimal));
            cart.Columns.Add("line_total", typeof(decimal));

            cart.Rows.Add(1, "PRD-001", "Produk A",
                quantity, price, quantity * price);

            return cart;
        }

        [TestMethod]
        public void Checkout_UserIdTidakValid_ReturnsError()
        {
            var result = service.ValidateCheckout(
                0, 10000, CreateCart(1, 5000));

            Assert.AreEqual("ID pengguna tidak valid.", result);
        }

        [TestMethod]
        public void Checkout_KeranjangKosong_ReturnsError()
        {
            DataTable cart = CreateCart(1, 5000);
            cart.Rows.Clear();

            var result = service.ValidateCheckout(1, 10000, cart);

            Assert.AreEqual("Keranjang masih kosong.", result);
        }

        [TestMethod]
        public void Checkout_KuantitasNol_ReturnsError()
        {
            var result = service.ValidateCheckout(
                1, 10000, CreateCart(0, 5000));

            Assert.AreEqual(
                "Jumlah produk harus lebih dari nol.", result);
        }

        [TestMethod]
        public void Checkout_KuantitasNegatif_ReturnsError()
        {
            var result = service.ValidateCheckout(
                1, 10000, CreateCart(-1, 5000));

            Assert.AreEqual(
                "Jumlah produk harus lebih dari nol.", result);
        }

        [TestMethod]
        public void Checkout_HargaNegatif_ReturnsError()
        {
            var result = service.ValidateCheckout(
                1, 10000, CreateCart(1, -5000));

            Assert.AreEqual("Harga produk tidak valid.", result);
        }

        [TestMethod]
        public void Checkout_PembayaranNegatif_ReturnsError()
        {
            var result = service.ValidateCheckout(
                1, -1000, CreateCart(1, 5000));

            Assert.AreEqual(
                "Pembayaran tidak boleh negatif.", result);
        }

        [TestMethod]
        public void Checkout_PembayaranKurang_ReturnsError()
        {
            var result = service.ValidateCheckout(
                1, 4000, CreateCart(1, 5000));

            Assert.AreEqual(
                "Uang pembayaran kurang dari total.", result);
        }

        [TestMethod]
        public void Checkout_DataValid_ReturnsInvoice()
        {
            var cart = CreateCart(2, 5000);

            var result = service.Checkout(1, 10000, cart);

            Assert.AreEqual("INV-TEST", result);
            Assert.AreEqual(1, fakeRepo.CheckoutCount);
            Assert.AreEqual(1, fakeRepo.LastUserId);
            Assert.AreEqual(10000m, fakeRepo.LastPaid);
        }
    }

    public class FakeSalesRepository : ISalesRepository
    {
        public int CheckoutCount;
        public int LastUserId;
        public decimal LastPaid;

        public DataTable SearchProducts(string keyword)
        {
            return new DataTable();
        }

        public string Checkout(
            int userId,
            string paymentMethod,
            decimal paid,
            DataTable cart)
        {
            CheckoutCount++;
            LastUserId = userId;
            LastPaid = paid;

            return "INV-TEST";
        }
    }
}
