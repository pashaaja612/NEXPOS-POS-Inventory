using System.Data;

namespace POSInventory.DAL
{
    public interface IReturnRepository
    {
        DataTable FindSale(string invoice);
        void ReturnItem(int userId, long saleId, int productId, int quantity);
    }
}
