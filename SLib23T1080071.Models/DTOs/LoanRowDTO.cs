using System;

namespace SLib23T1080001.Models.DTOs
{
    public class LoanRowDTO
    {
        public int LoanItemId { get; set; }
        public string LoanCode { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime BorrowedAt { get; set; }
        public DateTime DueAt { get; set; }
    }
}