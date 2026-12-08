using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class LoanRepository : ILoanRepository
    {
        private readonly DbHelper _dbHelper;

        public LoanRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<IEnumerable<LoanRowDTO>> ListBorrowingAsync()
        {
            using var connection = _dbHelper.GetConnection();
            string sql = @"
                SELECT li.LoanItemId, l.LoanCode, m.FullName, c.Barcode,
                       b.Title, l.BorrowedAt, li.DueAt
                FROM LoanItems li
                JOIN Loans l ON l.LoanId = li.LoanId
                JOIN Members m ON m.MemberId = l.MemberId
                JOIN BookCopies c ON c.BookCopyId = li.BookCopyId
                JOIN Books b ON b.BookId = c.BookId
                WHERE li.ItemStatus = 'Borrowed'
                ORDER BY li.DueAt;";
            return await connection.QueryAsync<LoanRowDTO>(sql);
        }

        public async Task BorrowAsync(string memberCode, string barcode)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            using var tran = await connection.BeginTransactionAsync();

            var member = await connection.QueryFirstOrDefaultAsync<MemberInfo>(@"
                SELECT m.MemberId, m.MemberStatus, m.ExpiredAt,
                       t.MaxActiveLoans, t.LoanPeriodDays
                FROM Members m
                JOIN MemberTypes t ON t.MemberTypeId = m.MemberTypeId
                WHERE m.MemberCode = @memberCode
                FOR UPDATE;", new { memberCode }, tran);

            if (member == null)
                throw new Exception("Không tìm thấy độc giả.");
            if (member.MemberStatus != "Active" || member.ExpiredAt < DateTime.Today)
                throw new Exception("Thẻ độc giả không còn hiệu lực.");

            int count = await connection.ExecuteScalarAsync<int>(@"
                SELECT COUNT(*) FROM LoanItems li
                JOIN Loans l ON l.LoanId = li.LoanId
                WHERE l.MemberId = @MemberId AND li.ItemStatus = 'Borrowed';",
                new { member.MemberId }, tran);

            if (count >= member.MaxActiveLoans)
                throw new Exception("Độc giả đã mượn đủ số sách cho phép.");

            int? copyId = await connection.ExecuteScalarAsync<int?>(@"
                SELECT BookCopyId FROM BookCopies
                WHERE Barcode = @barcode AND CopyStatus = 'Available'
                FOR UPDATE;", new { barcode }, tran);

            if (copyId == null)
                throw new Exception("Mã vạch không tồn tại hoặc sách không sẵn để mượn.");

            var now = DateTime.Now;
            int loanId = await connection.ExecuteScalarAsync<int>(@"
                INSERT INTO Loans (LoanCode, MemberId, BorrowedAt)
                VALUES (@code, @MemberId, @now);
                SELECT LAST_INSERT_ID();",
                new { code = "PM" + now.ToString("yyyyMMddHHmmssfff"), member.MemberId, now }, tran);

            await connection.ExecuteAsync(@"
                INSERT INTO LoanItems (LoanId, BookCopyId, DueAt)
                VALUES (@loanId, @copyId, @dueAt);
                UPDATE BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId = @copyId;",
                new { loanId, copyId, dueAt = now.AddDays(member.LoanPeriodDays) }, tran);

            await tran.CommitAsync();
        }

        private class MemberInfo
        {
            public int MemberId { get; set; }
            public string MemberStatus { get; set; } = "";
            public DateTime? ExpiredAt { get; set; }
            public int MaxActiveLoans { get; set; }
            public int LoanPeriodDays { get; set; }
        }
    }
}