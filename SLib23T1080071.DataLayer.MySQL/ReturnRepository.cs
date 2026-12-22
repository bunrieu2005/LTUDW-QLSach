using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class ReturnRepository : IReturnRepository
    {
        private readonly DbHelper _dbHelper;

        public ReturnRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<ReturnPageDTO> ListBorrowingItemsAsync(string? keyword, bool overdueOnly, int page, int pageSize)
        {
            using var connection = _dbHelper.GetConnection();

            string where = " WHERE li.ItemStatus = 'Borrowed' ";
            var like = LoanSql.LikePattern(keyword);
            if (like != null)
                where += @" AND (l.LoanCode LIKE @like OR m.MemberCode LIKE @like OR m.FullName LIKE @like
                                 OR c.Barcode LIKE @like OR b.Title LIKE @like) ";
            if (overdueOnly)
                where += " AND DATE(li.DueAt) < @today ";   // ngày "hôm nay" lấy theo giờ ứng dụng, không theo giờ server MySQL

            var result = await connection.QuerySingleAsync<ReturnPageDTO>(@"
                SELECT COUNT(*) AS TotalCount,
                       COUNT(CASE WHEN DATE(li.DueAt) < @today THEN 1 END) AS OverdueCount" +
                LoanSql.ItemFrom + where + ";", new { like, today = DateTime.Today });
            result.Keyword = keyword;
            result.OverdueOnly = overdueOnly;
            result.PageSize = pageSize;
            // Trả hết sách ở trang cuối thì trang đó không còn: lùi về trang cuối hiện có.
            result.Page = Math.Clamp(page, 1, result.TotalPages);

            result.Items = (await connection.QueryAsync<LoanItemRowDTO>(LoanSql.ItemSelect + where + @"
                ORDER BY li.DueAt, m.FullName, li.LoanItemId
                LIMIT @limit OFFSET @offset;",
                new { like, today = DateTime.Today, limit = pageSize, offset = (result.Page - 1) * pageSize })).ToList();
            return result;
        }

        public async Task<LoanItemRowDTO?> GetBorrowingItemByBarcodeAsync(string barcode)
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryFirstOrDefaultAsync<LoanItemRowDTO>(LoanSql.ItemSelect + @"
                WHERE c.Barcode = @barcode AND li.ItemStatus = 'Borrowed'
                LIMIT 1;", new { barcode });
        }

        public async Task<List<ReturnedItemDTO>> ReturnAsync(IReadOnlyDictionary<int, string> itemConditions)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var tran = await connection.BeginTransactionAsync();

            var ids = itemConditions.Keys.ToList();
            var items = await LockItemsAsync(connection, tran, ids);

            // Kiểm tra lại trong transaction: dòng nào đã được trả/báo mất bởi người khác thì hủy cả lượt.
            var errors = new List<string>();
            foreach (var id in ids.Where(id => items.All(x => x.LoanItemId != id)))
                errors.Add($"Lượt mượn #{id} không tồn tại.");
            foreach (var x in items.Where(x => x.ItemStatus != "Borrowed"))
                errors.Add($"{x.Barcode} ({x.Title}) đã được xử lý trước đó (trạng thái: {x.ItemStatus}).");
            if (errors.Count > 0)
                throw new BusinessRuleException("Không thể trả sách: " + string.Join(" ", errors), errors);

            var now = LoanSql.Now();

            // Dòng mượn -> Returned + ghi tình trạng; bản sao -> Available + cập nhật tình trạng vật lý.
            await connection.ExecuteAsync(@"
                UPDATE LoanItems
                SET ItemStatus = 'Returned', ReturnedAt = @Now, ReturnCondition = @Condition
                WHERE LoanItemId = @LoanItemId AND ItemStatus = 'Borrowed';

                UPDATE BookCopies
                SET CopyStatus = 'Available', CopyCondition = @Condition
                WHERE BookCopyId = @BookCopyId;",
                items.Select(x => new { Now = now, Condition = itemConditions[x.LoanItemId], x.LoanItemId, x.BookCopyId }),
                tran);

            await connection.ExecuteAsync(LoanSql.CompleteFinishedLoans,
                new { loanIds = items.Select(x => x.LoanId).Distinct().ToList() }, tran);

            await tran.CommitAsync();

            return items.Select(x => new ReturnedItemDTO
            {
                LoanItemId = x.LoanItemId,
                LoanId = x.LoanId,
                LoanCode = x.LoanCode,
                Barcode = x.Barcode,
                Title = x.Title,
                DueAt = x.DueAt,
                ReturnedAt = now
            }).ToList();
        }

        public async Task<ReturnedItemDTO> ReportLostAsync(int loanItemId, string? notes)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var tran = await connection.BeginTransactionAsync();

            var item = (await LockItemsAsync(connection, tran, new[] { loanItemId })).FirstOrDefault();
            if (item == null)
                throw new BusinessRuleException("Không tìm thấy lượt mượn.");
            if (item.ItemStatus != "Borrowed")
                throw new BusinessRuleException($"{item.Barcode} đã được xử lý trước đó (trạng thái: {item.ItemStatus}).");

            var now = LoanSql.Now();

            // Theo ràng buộc CK_LoanItems_ReturnedAt: ItemStatus = Lost thì ReturnedAt bắt buộc có giá trị
            // (hiểu là thời điểm ghi nhận mất).
            await connection.ExecuteAsync(@"
                UPDATE LoanItems
                SET ItemStatus = 'Lost', ReturnedAt = @now, Notes = LEFT(CONCAT_WS(' | ', Notes, @notes), 500)
                WHERE LoanItemId = @loanItemId AND ItemStatus = 'Borrowed';

                UPDATE BookCopies
                SET CopyStatus = 'Lost'
                WHERE BookCopyId = @bookCopyId;",
                new { now, notes, loanItemId, bookCopyId = item.BookCopyId }, tran);

            await connection.ExecuteAsync(LoanSql.CompleteFinishedLoans,
                new { loanIds = new[] { item.LoanId } }, tran);

            await tran.CommitAsync();

            return new ReturnedItemDTO
            {
                LoanItemId = item.LoanItemId,
                LoanId = item.LoanId,
                LoanCode = item.LoanCode,
                Barcode = item.Barcode,
                Title = item.Title,
                DueAt = item.DueAt,
                ReturnedAt = now
            };
        }

        /// <summary>Đọc và KHÓA (FOR UPDATE) các dòng mượn cần xử lý, kèm bản sao và phiếu tương ứng.</summary>
        private static async Task<List<LockedItem>> LockItemsAsync(
            MySqlConnector.MySqlConnection connection, MySqlConnector.MySqlTransaction tran, IReadOnlyCollection<int> ids)
        {
            return (await connection.QueryAsync<LockedItem>(@"
                SELECT li.LoanItemId, li.LoanId, li.BookCopyId, li.ItemStatus, li.DueAt,
                       l.LoanCode, c.Barcode, b.Title
                FROM LoanItems li
                JOIN Loans l      ON l.LoanId = li.LoanId
                JOIN BookCopies c ON c.BookCopyId = li.BookCopyId
                JOIN Books b      ON b.BookId = c.BookId
                WHERE li.LoanItemId IN @ids
                FOR UPDATE;", new { ids }, tran)).ToList();
        }

        private class LockedItem
        {
            public int LoanItemId { get; set; }
            public int LoanId { get; set; }
            public int BookCopyId { get; set; }
            public string ItemStatus { get; set; } = "";
            public DateTime DueAt { get; set; }
            public string LoanCode { get; set; } = "";
            public string Barcode { get; set; } = "";
            public string Title { get; set; } = "";
        }
    }
}
