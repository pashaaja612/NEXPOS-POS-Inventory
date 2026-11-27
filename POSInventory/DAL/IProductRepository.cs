
using System.Data;

namespace POSInventory.DAL
{
    public interface IProductRepository
    {
        DataTable GetAll(string keyword);
        DataTable GetCategories();

        void Insert(string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock);

        void Update(int id, string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock);

        void Deactivate(int id);
    }
}
