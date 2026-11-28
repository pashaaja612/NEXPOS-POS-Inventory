using System;
using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using POSInventory.BLL;
using POSInventory.DAL;

namespace POSInventory.Tests
{
    [TestClass]
    public class ReturnServiceTests
    {
        private FakeReturnRepository fakeRepo;
        private ReturnService service;

        [TestInitialize]
        public void Setup()
        {
            fakeRepo = new FakeReturnRepository();
            service = new ReturnService(fakeRepo);
        }

        [TestMethod]
        public void ReturnItem_UserTidakValid_ReturnsError()
        {
            Assert.AreEqual("ID pengguna tidak valid.", service.ReturnItem(0, 1, 1, 1));
            Assert.AreEqual(0, fakeRepo.returnCalls);
        }

        [TestMethod]
        public void ReturnItem_TransaksiTidakValid_ReturnsError()
        {
            Assert.AreEqual("ID transaksi tidak valid.", service.ReturnItem(1, 0, 1, 1));
            Assert.AreEqual(0, fakeRepo.returnCalls);
        }

        [TestMethod]
        public void ReturnItem_ProdukTidakValid_ReturnsError()
        {
            Assert.AreEqual("ID produk tidak valid.", service.ReturnItem(1, 1, 0, 1));
            Assert.AreEqual(0, fakeRepo.returnCalls);
        }

        [TestMethod]
        public void ReturnItem_JumlahNol_ReturnsError()
        {
            Assert.AreEqual("Jumlah retur harus lebih dari nol.", service.ReturnItem(1, 1, 1, 0));
            Assert.AreEqual(0, fakeRepo.returnCalls);
        }

        [TestMethod]
        public void ReturnItem_DataValid_ReturnsSuccess()
        {
            Assert.AreEqual("Retur berhasil dicatat dan stok diperbarui.", service.ReturnItem(1, 1, 1, 2));
            Assert.AreEqual(1, fakeRepo.returnCalls);
        }

        [TestMethod]
        public void FindSale_InvoiceKosong_ThrowsException()
        {
            Assert.ThrowsException<ArgumentException>(() => service.FindSale(" "));
            Assert.AreEqual(0, fakeRepo.findCalls);
        }

        [TestMethod]
        public void FindSale_InvoiceValid_MemanggilRepository()
        {
            DataTable result = service.FindSale(" INV-001 ");
            Assert.IsNotNull(result);
            Assert.AreEqual("INV-001", fakeRepo.lastInvoice);
            Assert.AreEqual(1, fakeRepo.findCalls);
        }

        private class FakeReturnRepository : IReturnRepository
        {
            public int returnCalls;
            public int findCalls;
            public string lastInvoice;

            public DataTable FindSale(string invoice)
            {
                findCalls++;
                lastInvoice = invoice;
                return new DataTable();
            }

            public void ReturnItem(int userId, long saleId, int productId, int quantity)
            {
                returnCalls++;
            }
        }
    }
}
