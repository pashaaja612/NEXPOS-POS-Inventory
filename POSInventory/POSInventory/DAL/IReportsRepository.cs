using System;
using System.Data;

namespace POSInventory.DAL
{
    public interface IReportsRepository
    {
        DataTable GetSalesReport(DateTime startDate, DateTime endDate);
        DataTable GetSalesSummary(DateTime startDate, DateTime endDate);
    }
}
