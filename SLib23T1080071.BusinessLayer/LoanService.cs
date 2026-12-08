using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.BusinessLayer
{
    public class LoanService
    {
        private readonly ILoanRepository _repository;

        public LoanService(ILoanRepository repository)
        {
            _repository = repository;
        }

        public Task<IEnumerable<LoanRowDTO>> ListBorrowingAsync()
            => _repository.ListBorrowingAsync();

        public Task BorrowAsync(string memberCode, string barcode)
        {
            if (string.IsNullOrWhiteSpace(memberCode) || string.IsNullOrWhiteSpace(barcode))
                throw new Exception("Vui lòng nhập mã độc giả và mã vạch sách.");

            return _repository.BorrowAsync(memberCode.Trim(), barcode.Trim());
        }
    }
}