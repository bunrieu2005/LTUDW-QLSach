using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dapper;
using MySqlConnector;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models;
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

        public async Task<MemberLoanInfoDTO?> GetMemberAsync(string memberCode)
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryFirstOrDefaultAsync<MemberLoanInfoDTO>(@"
                SELECT m.MemberId, m.MemberCode, m.FullName, m.Phone, m.MemberStatus, m.ExpiredAt,
                       t.TypeName, t.IsActive AS TypeIsActive, t.MaxActiveLoans, t.LoanPeriodDays
                FROM Members m
                JOIN MemberTypes t ON t.MemberTypeId = m.MemberTypeId
                WHERE m.MemberCode = @memberCode;", new { memberCode });
        }

        public async Task<IEnumerable<LoanItemRowDTO>> ListBorrowingByMemberAsync(int memberId)
        {
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryAsync<LoanItemRowDTO>(LoanSql.ItemSelect + @"
                WHERE l.MemberId = @memberId AND li.ItemStatus = 'Borrowed'
                ORDER BY li.DueAt, li.LoanItemId;", new { memberId });
        }

        public async Task<IEnumerable<CopyForLoanDTO>> GetCopiesByBarcodesAsync(IReadOnlyCollection<string> barcodes)
        {
            if (barcodes.Count == 0) return Enumerable.Empty<CopyForLoanDTO>();
            using var connection = _dbHelper.GetConnection();
            return await connection.QueryAsync<CopyForLoanDTO>(@"
                SELECT c.BookCopyId, c.Barcode, c.CopyStatus, b.BookId, b.Title, b.IsActive AS BookIsActive,
                       loc.LocationName
                FROM BookCopies c
                JOIN Books b ON b.BookId = c.BookId
                LEFT JOIN Locations loc ON loc.LocationId = c.LocationId
                WHERE c.Barcode IN @barcodes;", new { barcodes });
        }

        public async Task<IEnumerable<BookForLoanDTO>> SearchBooksForLoanAsync(string keyword, int limit)
        {
            using var connection = _dbHelper.GetConnection();
            // Mỗi đầu sách 1 dòng; gợi ý sẵn 1 bản sao đang Sẵn sàng (ưu tiên đúng mã vạch nếu người dùng gõ mã vạch).
            return await connection.QueryAsync<BookForLoanDTO>(@"
              SELECT * FROM (
                SELECT b.BookId, b.Title, b.ISBN,
                       (SELECT GROUP_CONCAT(a.AuthorName ORDER BY ba.AuthorOrder SEPARATOR ', ')
                        FROM BookAuthors ba JOIN Authors a ON a.AuthorId = ba.AuthorId
                        WHERE ba.BookId = b.BookId) AS Authors,
                       (SELECT COUNT(*) FROM BookCopies c
                        WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available') AS AvailableCount,
                       (SELECT c.Barcode FROM BookCopies c
                        WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available'
                        ORDER BY (c.Barcode = @keyword) DESC, c.Barcode LIMIT 1) AS Barcode,
                       (SELECT loc.LocationName FROM BookCopies c
                        LEFT JOIN Locations loc ON loc.LocationId = c.LocationId
                        WHERE c.BookId = b.BookId AND c.CopyStatus = 'Available'
                        ORDER BY (c.Barcode = @keyword) DESC, c.Barcode LIMIT 1) AS LocationName
                FROM Books b
                WHERE b.IsActive = 1
                  AND (b.Title LIKE @like OR b.ISBN LIKE @like
                       OR EXISTS (SELECT 1 FROM BookAuthors ba JOIN Authors a ON a.AuthorId = ba.AuthorId
                                  WHERE ba.BookId = b.BookId AND a.AuthorName LIKE @like)
                       OR EXISTS (SELECT 1 FROM BookCopies c
                                  WHERE c.BookId = b.BookId AND c.Barcode LIKE @like))
              ) x
              ORDER BY (x.AvailableCount = 0), x.Title   -- còn sách lên trước
              LIMIT @limit;", new { keyword, like = LoanSql.LikePattern(keyword), limit });
        }

        public async Task<int> CreateLoanAsync(int memberId, int maxActiveLoans, IReadOnlyCollection<int> copyIds,
                                               DateTime dueAt, string? notes)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var tran = await connection.BeginTransactionAsync();

            // 1. Khóa dòng độc giả: hai quầy cùng lập phiếu cho một độc giả sẽ phải xếp hàng,
            //    nên không thể cùng vượt quá giới hạn số sách.
            var memberStatus = await connection.QueryFirstOrDefaultAsync<string>(
                "SELECT MemberStatus FROM Members WHERE MemberId = @memberId FOR UPDATE;",
                new { memberId }, tran);
            if (memberStatus == null)
                throw new BusinessRuleException("Không tìm thấy độc giả.");
            if (memberStatus != "Active")
                throw new BusinessRuleException("Thẻ độc giả không ở trạng thái hoạt động.");

            // 2. Đếm lại số sách đang mượn (trong transaction, sau khi đã khóa).
            int borrowing = await connection.ExecuteScalarAsync<int>(@"
                SELECT COUNT(*) FROM LoanItems li
                JOIN Loans l ON l.LoanId = li.LoanId
                WHERE l.MemberId = @memberId AND li.ItemStatus = 'Borrowed';",
                new { memberId }, tran);
            if (borrowing + copyIds.Count > maxActiveLoans)
                throw new BusinessRuleException(
                    $"Độc giả đang mượn {borrowing} cuốn, giới hạn {maxActiveLoans} cuốn; không thể mượn thêm {copyIds.Count} cuốn.");

            // 3. Khóa các bản sao và kiểm tra lại trạng thái (có thể vừa bị quầy khác cho mượn).
            var copies = (await connection.QueryAsync<LockedCopy>(@"
                SELECT BookCopyId, Barcode, CopyStatus FROM BookCopies
                WHERE BookCopyId IN @copyIds
                FOR UPDATE;", new { copyIds }, tran)).ToList();

            var changed = copies.Where(c => c.CopyStatus != "Available").Select(c => c.Barcode).ToList();
            if (copies.Count != copyIds.Count || changed.Count > 0)
                throw new BusinessRuleException(
                    "Một số bản sao vừa thay đổi trạng thái, vui lòng kiểm tra lại: " + string.Join(", ", changed));

            // Mỗi bản sao chỉ được có 1 lượt mượn đang mở (tương đương unique index UX_LoanItems_ActiveCopy).
            int openLoans = await connection.ExecuteScalarAsync<int>(@"
                SELECT COUNT(*) FROM LoanItems
                WHERE BookCopyId IN @copyIds AND ItemStatus = 'Borrowed';", new { copyIds }, tran);
            if (openLoans > 0)
                throw new BusinessRuleException("Có bản sao đang nằm trong một phiếu mượn khác chưa trả.");

            // 4. Ghi phiếu mượn.
            var now = LoanSql.Now();
            int loanId;
            try
            {
                loanId = await connection.ExecuteScalarAsync<int>(@"
                    INSERT INTO Loans (LoanCode, MemberId, BorrowedAt, LoanStatus, Notes)
                    VALUES (@code, @memberId, @now, 'Active', @notes);
                    SELECT LAST_INSERT_ID();",
                    new { code = "PM" + now.ToString("yyyyMMddHHmmss") + Random.Shared.Next(100, 1000), memberId, now, notes },
                    tran);
            }
            catch (MySqlException ex) when (ex.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
            {
                throw new BusinessRuleException("Trùng mã phiếu mượn, vui lòng bấm lập phiếu lại.");
            }

            // 5. Ghi chi tiết + đổi trạng thái bản sao sang OnLoan.
            await connection.ExecuteAsync(@"
                INSERT INTO LoanItems (LoanId, BookCopyId, DueAt, ItemStatus)
                VALUES (@LoanId, @BookCopyId, @DueAt, 'Borrowed');",
                copyIds.Select(id => new { LoanId = loanId, BookCopyId = id, DueAt = dueAt }), tran);

            await connection.ExecuteAsync(
                "UPDATE BookCopies SET CopyStatus = 'OnLoan' WHERE BookCopyId IN @copyIds;",
                new { copyIds }, tran);

            await tran.CommitAsync();
            return loanId;
        }

        public async Task<LoanListDTO> ListLoansAsync(string? keyword, string? status, int page, int pageSize)
        {
            using var connection = _dbHelper.GetConnection();

            var where = new List<string>();
            var parameters = new DynamicParameters();
            parameters.Add("today", DateTime.Today);

            var like = LoanSql.LikePattern(keyword);
            if (like != null)
            {
                where.Add("(l.LoanCode LIKE @like OR m.MemberCode LIKE @like OR m.FullName LIKE @like)");
                parameters.Add("like", like);
            }

            if (status == "Overdue")
            {
                where.Add(@"EXISTS (SELECT 1 FROM LoanItems x
                                    WHERE x.LoanId = l.LoanId AND x.ItemStatus = 'Borrowed' AND DATE(x.DueAt) < @today)");
            }
            else if (!string.IsNullOrEmpty(status))
            {
                where.Add("l.LoanStatus = @status");
                parameters.Add("status", status);
            }

            string whereSql = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";

            int total = await connection.ExecuteScalarAsync<int>($@"
                SELECT COUNT(*) FROM Loans l
                JOIN Members m ON m.MemberId = l.MemberId
                {whereSql};", parameters);

            parameters.Add("limit", pageSize);
            parameters.Add("offset", (page - 1) * pageSize);

            var items = await connection.QueryAsync<LoanSummaryDTO>(SummarySelect + $@"
                {whereSql}
                GROUP BY l.LoanId, l.LoanCode, m.MemberCode, m.FullName, m.Phone, t.TypeName, l.BorrowedAt, l.LoanStatus, l.Notes
                ORDER BY l.BorrowedAt DESC, l.LoanId DESC
                LIMIT @limit OFFSET @offset;", parameters);

            return new LoanListDTO
            {
                Items = items.ToList(),
                TotalCount = total,
                Page = page,
                PageSize = pageSize,
                Keyword = keyword,
                Status = status
            };
        }

        public async Task<LoanDetailDTO?> GetLoanAsync(int loanId)
        {
            using var connection = _dbHelper.GetConnection();

            var header = await connection.QueryFirstOrDefaultAsync<LoanSummaryDTO>(SummarySelect + @"
                WHERE l.LoanId = @loanId
                GROUP BY l.LoanId, l.LoanCode, m.MemberCode, m.FullName, m.Phone, t.TypeName, l.BorrowedAt, l.LoanStatus, l.Notes;",
                new { loanId, today = DateTime.Today });
            if (header == null) return null;

            var items = await connection.QueryAsync<LoanItemRowDTO>(LoanSql.ItemSelect + @"
                WHERE li.LoanId = @loanId
                ORDER BY li.LoanItemId;", new { loanId });

            return new LoanDetailDTO { Header = header, Items = items.ToList() };
        }

        public async Task CancelLoanAsync(int loanId, string reason)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            await using var tran = await connection.BeginTransactionAsync();

            var loan = await connection.QueryFirstOrDefaultAsync<LockedLoan>(
                "SELECT LoanId, LoanStatus, BorrowedAt FROM Loans WHERE LoanId = @loanId FOR UPDATE;",
                new { loanId }, tran);
            if (loan == null)
                throw new BusinessRuleException("Không tìm thấy phiếu mượn.");
            if (loan.LoanStatus != "Active")
                throw new BusinessRuleException("Chỉ hủy được phiếu đang ở trạng thái Đang mượn.");
            if (loan.BorrowedAt.Date != DateTime.Today)
                throw new BusinessRuleException("Chỉ hủy được phiếu lập trong ngày hôm nay (dùng cho trường hợp lập nhầm).");

            var statuses = (await connection.QueryAsync<string>(
                "SELECT ItemStatus FROM LoanItems WHERE LoanId = @loanId FOR UPDATE;",
                new { loanId }, tran)).ToList();
            if (statuses.Any(s => s != "Borrowed"))
                throw new BusinessRuleException("Phiếu đã có sách được trả hoặc báo mất, không thể hủy.");

            var now = LoanSql.Now();
            var note = "Hủy phiếu: " + reason;

            // CSDL chỉ cho ItemStatus = Borrowed/Returned/Lost, nên dòng mượn của phiếu hủy được đóng
            // bằng 'Returned' (kèm ghi chú), bản sao trở lại kệ.
            await connection.ExecuteAsync(@"
                UPDATE BookCopies c
                JOIN LoanItems li ON li.BookCopyId = c.BookCopyId
                SET c.CopyStatus = 'Available'
                WHERE li.LoanId = @loanId AND li.ItemStatus = 'Borrowed';

                UPDATE LoanItems
                SET ItemStatus = 'Returned', ReturnedAt = @now, Notes = @note
                WHERE LoanId = @loanId AND ItemStatus = 'Borrowed';

                UPDATE Loans
                SET LoanStatus = 'Cancelled', Notes = CONCAT_WS(' | ', Notes, @note)
                WHERE LoanId = @loanId;", new { loanId, now, note }, tran);

            await tran.CommitAsync();
        }

        /// <summary>
        /// SELECT tóm tắt phiếu mượn (cần nối WHERE + GROUP BY phía sau).
        /// Tham số @today = ngày hiện tại theo giờ ứng dụng (tránh lệch múi giờ với server MySQL).
        /// </summary>
        private const string SummarySelect = @"
            SELECT l.LoanId, l.LoanCode, m.MemberCode, m.FullName, m.Phone AS MemberPhone, t.TypeName AS MemberTypeName,
                   l.BorrowedAt, l.LoanStatus, l.Notes,
                   COUNT(li.LoanItemId) AS TotalItems,
                   CAST(COALESCE(SUM(li.ItemStatus = 'Borrowed'), 0) AS SIGNED) AS BorrowingItems,
                   CAST(COALESCE(SUM(li.ItemStatus = 'Lost'), 0) AS SIGNED) AS LostItems,
                   CAST(COALESCE(SUM(li.ItemStatus = 'Borrowed' AND DATE(li.DueAt) < @today), 0) AS SIGNED) AS OverdueItems
            FROM Loans l
            JOIN Members m ON m.MemberId = l.MemberId
            JOIN MemberTypes t ON t.MemberTypeId = m.MemberTypeId
            LEFT JOIN LoanItems li ON li.LoanId = l.LoanId ";

        private class LockedCopy
        {
            public int BookCopyId { get; set; }
            public string Barcode { get; set; } = "";
            public string CopyStatus { get; set; } = "";
        }

        private class LockedLoan
        {
            public int LoanId { get; set; }
            public string LoanStatus { get; set; } = "";
            public DateTime BorrowedAt { get; set; }
        }
    }
}
