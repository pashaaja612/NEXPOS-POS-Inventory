using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using POSInventory.BLL;
using POSInventory.DAL;

namespace POSInventory.Tests
{
    [TestClass]
    public class PurchaseServiceTests
    {
        private FakePurchaseRepository fakeRepo;
        private PurchaseService service;

        [TestInitialize]
        public void Setup()
        {
            fakeRepo = new FakePurchaseRepository();
            service = new PurchaseService(fakeRepo);
        }

        private DataTable CreateCart(int quantity, decimal cost)
        {
            DataTable cart = new DataTable();
            cart.Columns.Add("product_id", typeof(int));
            cart.Columns.Add("quantity", typeof(int));
            cart.Columns.Add("unit_cost", typeof(decimal));

            cart.Rows.Add(1, quantity, cost);
            return cart;
        }

        [TestMethod]
        public void Purchase_UserIdTidakValid_ReturnsError()
        {
            var result = service.ValidatePurchase(0, 1, CreateCart(1, 5000));
            Assert.AreEqual("ID pengguna tidak valid.", result);
        }

        [TestMethod]
        public void Purchase_SupplierTidakValid_ReturnsError()
        {
            var result = service.ValidatePurchase(1, 0, CreateCart(1, 5000));
            Assert.AreEqual("Supplier belum dipilih.", result);
        }

        [TestMethod]
        public void Purchase_KeranjangKosong_ReturnsError()
        {
            DataTable cart = CreateCart(1, 5000);
            cart.Rows.Clear();

            var result = service.ValidatePurchase(1, 1, cart);
            Assert.AreEqual("Keranjang pembelian masih kosong.", result);
        }

        [TestMethod]
        public void Purchase_StrukturDataTidakValid_ReturnsError()
        {
            DataTable cart = new DataTable();
            cart.Columns.Add("product_id", typeof(int));

            var result = service.ValidatePurchase(1, 1, cart);
            Assert.AreEqual("Struktur data pembelian tidak valid.", result);
        }

        [TestMethod]
        public void Purchase_KuantitasNol_ReturnsError()
        {
            var result = service.ValidatePurchase(1, 1, CreateCart(0, 5000));
            Assert.AreEqual("Jumlah pembelian harus lebih dari nol.", result);
        }

        [TestMethod]
        public void Purchase_HargaNegatif_ReturnsError()
        {
            var result = service.ValidatePurchase(1, 1, CreateCart(1, -5000));
            Assert.AreEqual("Harga beli tidak boleh negatif.", result);
        }

        [TestMethod]
        public void Purchase_ProdukDuplikat_ReturnsError()
        {
            DataTable cart = CreateCart(1, 5000);
            cart.Rows.Add(1, 2, 6000);

            var result = service.ValidatePurchase(1, 1, cart);
            Assert.AreEqual("Produk yang sama tidak boleh dimasukkan dua kali.", result);
        }

        [TestMethod]
        public void Purchase_DataValid_ReturnsSuccess()
        {
            var result = service.ReceivePurchase(1, 2, CreateCart(2, 5000));

            Assert.AreEqual("Pembelian berhasil dicatat dan stok diperbarui.", result);
            Assert.AreEqual(1, fakeRepo.ReceiveCount);
            Assert.AreEqual(1, fakeRepo.LastUserId);
            Assert.AreEqual(2, fakeRepo.LastSupplierId);
        }

        [TestMethod]
        public void Purchase_DataTidakValid_TidakMemanggilRepository()
        {
            var result = service.ReceivePurchase(1, 2, CreateCart(0, 5000));

            Assert.IsNotNull(result);
            Assert.AreEqual(0, fakeRepo.ReceiveCount);
        }
    }

    public class FakePurchaseRepository : IPurchaseRepository
    {
        public int ReceiveCount;
        public int LastUserId;
        public int LastSupplierId;

        public DataTable GetSuppliers()
        {
            return new DataTable();
        }

        public DataTable GetProducts()
        {
            return new DataTable();
        }

        public void ReceivePurchase(int userId, int supplierId, DataTable items)
        {
            ReceiveCount++;
            LastUserId = userId;
            LastSupplierId = supplierId;
        }
    }
}
