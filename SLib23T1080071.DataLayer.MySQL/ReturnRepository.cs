using System;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class ReturnRepository : IReturnRepository
    {
        private readonly DbHelper _dbHelper;

        public ReturnRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task ReturnAsync(int loanItemId, string condition)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            using var tran = await connection.BeginTransactionAsync();

            // Khóa phiếu mượn để hai lượt trả cùng phiếu không chạy chồng nhau
            int? loanId = await connection.ExecuteScalarAsync<int?>(@"
                SELECT l.LoanId FROM Loans l
                JOIN LoanItems li ON li.LoanId = l.LoanId
                WHERE li.LoanItemId = @loanItemId AND li.ItemStatus = 'Borrowed'
                FOR UPDATE;", new { loanItemId }, tran);

            if (loanId == null)
                throw new Exception("Sách này đã được trả hoặc không tồn tại.");

            await connection.ExecuteAsync(@"
                UPDATE LoanItems li
                JOIN BookCopies c ON c.BookCopyId = li.BookCopyId
                SET li.ItemStatus = 'Returned', li.ReturnedAt = @now,
                    li.ReturnCondition = @condition,
                    c.CopyStatus = 'Available', c.CopyCondition = @condition
                WHERE li.LoanItemId = @loanItemId;

                UPDATE Loans SET LoanStatus = 'Completed'
                WHERE LoanId = @loanId AND NOT EXISTS
                    (SELECT 1 FROM LoanItems WHERE LoanId = @loanId AND ItemStatus = 'Borrowed');",
                new { loanItemId, loanId, condition, now = DateTime.Now }, tran);

            await tran.CommitAsync();
        }
    }
}