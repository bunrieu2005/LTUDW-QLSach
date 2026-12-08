using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface ILoanRepository
    {
        Task<IEnumerable<LoanRowDTO>> ListBorrowingAsync();
        Task BorrowAsync(string memberCode, string barcode);
    }
}