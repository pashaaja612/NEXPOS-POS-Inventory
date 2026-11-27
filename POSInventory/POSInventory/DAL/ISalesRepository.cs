
using System.Data;

namespace POSInventory.DAL
{
    public interface ISalesRepository
    {
        DataTable SearchProducts(string keyword);

        string Checkout(
            int userId,
            string paymentMethod,
            decimal paid,
            DataTable cart);
    }
}
