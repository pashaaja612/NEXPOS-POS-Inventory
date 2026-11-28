using System;
using System.Data;
using POSInventory.DAL;

namespace POSInventory.BLL
{
    public class ReportsService
    {
        private readonly IReportsRepository repo;

        public ReportsService(IReportsRepository repository)
        {
            repo = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public DataTable GetSalesReport(DateTime startDate, DateTime endDate)
        {
            ValidateDateRange(startDate, endDate);
            return repo.GetSalesReport(startDate.Date, endDate.Date);
        }

        public DataTable GetSalesSummary(DateTime startDate, DateTime endDate)
        {
            ValidateDateRange(startDate, endDate);
            return repo.GetSalesSummary(startDate.Date, endDate.Date);
        }

        private void ValidateDateRange(DateTime startDate, DateTime endDate)
        {
            if (startDate.Date > endDate.Date)
                throw new ArgumentException("Tanggal awal tidak boleh melebihi tanggal akhir.");
        }
    }
}
