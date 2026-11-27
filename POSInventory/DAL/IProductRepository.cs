using System.Data;

namespace POSInventory.DAL
{
    public interface IProductRepository
    {
        DataTable GetAll(string keyword);
        DataTable GetCategories();

        bool IsProductCodeExists(string code, int excludeId = 0);
        bool IsBarcodeExists(string barcode, int excludeId = 0);

        void Insert(string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock);

        void Update(int id, string code, string barcode, string name,
            int categoryId, decimal buy, decimal sell,
            int stock, int minStock);

        void Deactivate(int id);
    }
}