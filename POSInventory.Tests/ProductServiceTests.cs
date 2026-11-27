
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using POSInventory.BLL;
using POSInventory.DAL;

namespace POSInventory.Tests
{
    [TestClass]
    public class ProductServiceTests
    {
        private FakeProductRepository fakeRepo;
        private ProductService service;

        [TestInitialize]
        public void Setup()
        {
            fakeRepo = new FakeProductRepository();
            service = new ProductService(fakeRepo);
        }

        [TestMethod]
        public void SaveProduct_KodeKosong_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "", "", "Produk A", 1, 5000, 7500, 10, 2);

            Assert.AreEqual("Kode produk wajib diisi.", result);
            Assert.AreEqual(0, fakeRepo.InsertCount);
        }

        [TestMethod]
        public void SaveProduct_NamaKosong_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "", "", 1, 5000, 7500, 10, 2);

            Assert.AreEqual("Nama produk wajib diisi.", result);
        }

        [TestMethod]
        public void SaveProduct_KategoriTidakValid_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "", "Produk A", 0, 5000, 7500, 10, 2);

            Assert.AreEqual("Kategori produk belum dipilih.", result);
        }

        [TestMethod]
        public void SaveProduct_HargaNegatif_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "", "Produk A", 1, -1000, 7500, 10, 2);

            Assert.AreEqual("Harga tidak boleh negatif.", result);
        }

        [TestMethod]
        public void SaveProduct_HargaJualLebihRendah_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "", "Produk A", 1, 10000, 8000, 10, 2);

            Assert.AreEqual(
                "Harga jual tidak boleh lebih kecil dari harga beli.",
                result);
        }

        [TestMethod]
        public void SaveProduct_StokNegatif_ReturnsError()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "", "Produk A", 1, 5000, 7500, -1, 2);

            Assert.AreEqual("Stok tidak boleh negatif.", result);
        }

        [TestMethod]
        public void SaveProduct_KodeProdukDuplikat_ReturnsError()
        {
            fakeRepo.ProductCodeExists = true;

            var result = service.SaveProduct(
                0, "PRD-001", "", "Produk A",
                1, 5000, 7500, 10, 2);

            Assert.AreEqual("Kode produk sudah digunakan.", result);
            Assert.AreEqual(0, fakeRepo.InsertCount);
        }

        [TestMethod]
        public void SaveProduct_BarcodeDuplikat_ReturnsError()
        {
            fakeRepo.BarcodeExists = true;

            var result = service.SaveProduct(
                0, "PRD-001", "8990001", "Produk A",
                1, 5000, 7500, 10, 2);

            Assert.AreEqual("Barcode sudah digunakan.", result);
            Assert.AreEqual(0, fakeRepo.InsertCount);
        }

        [TestMethod]
        public void SaveProduct_DataValid_InsertProduct()
        {
            var result = service.SaveProduct(
                0, "PRD-001", "8990001", "Produk A",
                1, 5000, 7500, 10, 2);

            Assert.AreEqual("Produk berhasil ditambahkan.", result);
            Assert.AreEqual(1, fakeRepo.InsertCount);
        }

        [TestMethod]
        public void SaveProduct_IdValid_UpdateProduct()
        {
            var result = service.SaveProduct(
                1, "PRD-001", "8990001", "Produk A",
                1, 5000, 7500, 10, 2);

            Assert.AreEqual("Produk berhasil diperbarui.", result);
            Assert.AreEqual(1, fakeRepo.UpdateCount);
        }

        [TestMethod]
        public void DeactivateProduct_IdTidakValid_ReturnsError()
        {
            var result = service.DeactivateProduct(0);

            Assert.AreEqual("ID produk tidak valid.", result);
            Assert.AreEqual(0, fakeRepo.DeactivateCount);
        }

        [TestMethod]
        public void DeactivateProduct_IdValid_DeactivatesProduct()
        {
            var result = service.DeactivateProduct(1);

            Assert.AreEqual("Produk berhasil dinonaktifkan.", result);
            Assert.AreEqual(1, fakeRepo.DeactivateCount);
        }
    }

    public class FakeProductRepository : IProductRepository
    {
        public int InsertCount;
        public int UpdateCount;
        public int DeactivateCount;

        public bool ProductCodeExists;
        public bool BarcodeExists;

        public DataTable GetAll(string keyword)
        {
            return new DataTable();
        }

        public DataTable GetCategories()
        {
            return new DataTable();
        }

        public bool IsProductCodeExists(string code, int excludeId = 0)
        {
            return ProductCodeExists;
        }

        public bool IsBarcodeExists(string barcode, int excludeId = 0)
        {
            return BarcodeExists;
        }

        public void Insert(
            string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock)
        {
            InsertCount++;
        }

        public void Update(
            int id, string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock)
        {
            UpdateCount++;
        }

        public void Deactivate(int id)
        {
            DeactivateCount++;
        }
    }
}
