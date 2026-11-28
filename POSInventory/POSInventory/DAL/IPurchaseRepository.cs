using System.Data;

namespace POSInventory.DAL
{
    public interface IPurchaseRepository
    {
        DataTable GetSuppliers();
        DataTable GetProducts();
        void ReceivePurchase(int userId, int supplierId, DataTable items);
    }
}
