using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models;
using SLib23T1080001.Models.DTOs;

namespace SLib23T1080001.BusinessLayer
{
    /// <summary>
    /// Nghiệp vụ MƯỢN SÁCH.
    /// Quy tắc cho mượn (kiểm tra theo thứ tự):
    ///   R1. Độc giả phải tồn tại.
    ///   R2. Thẻ ở trạng thái Hoạt động (Active).
    ///   R3. Thẻ còn hạn sau hôm nay (ExpiredAt rỗng hoặc > hôm nay), để còn ít nhất 1 ngày mượn.
    ///   R4. Loại độc giả còn áp dụng (MemberTypes.IsActive).
    ///   R5. Không giữ sách quá hạn.
    ///   R6. Số sách đang mượn + số sách mượn thêm &lt;= MaxActiveLoans của loại độc giả.
    ///   R7. Mã vạch phải tồn tại.
    ///   R8. Bản sao phải ở trạng thái Sẵn sàng (Available).
    ///   R9. Đầu sách còn phục vụ (Books.IsActive).
    ///   R10. Không mượn 2 bản của cùng một đầu sách (trong phiếu, hoặc đang mượn từ trước).
    /// Quy tắc về ngày (thủ thư nhập ngày mượn và ngày dự kiến trả; số ngày mượn = ngày trả - ngày mượn):
    ///   D1. Ngày mượn không ở tương lai và không trước ngày đăng ký thẻ.
    ///   D2. Ngày dự kiến trả phải sau ngày mượn (mượn ít nhất 1 ngày).
    ///   D3. Số ngày mượn &lt;= LoanPeriodDays của loại độc giả.
    ///   D4. Ngày dự kiến trả không trước hôm nay (không lập phiếu vừa tạo đã quá hạn).
    ///   D5. Ngày dự kiến trả không sau ngày hết hạn thẻ.
    ///   D6. Ngày mượn không trước lần trả gần nhất của bản sao (tránh 2 lượt mượn chồng nhau).
    ///
    /// Quy tắc gia hạn (chọn từng cuốn còn đang mượn trong phiếu):
    ///   G1. Phiếu còn sách đang mượn; thẻ Hoạt động, chưa hết hạn, loại độc giả còn áp dụng.
    ///   G2. Độc giả không giữ sách quá hạn (quá hạn thì phải trả, không gia hạn).
    ///   G3. Số lần đã gia hạn của cuốn đó &lt; MaxRenewals của loại độc giả.
    ///   G4. Hạn mới sau hạn cũ, thêm tối đa LoanPeriodDays và không sau ngày hết hạn thẻ.
    /// </summary>
    public class LoanService
    {
        public const int MaxNotesLength = 250;
        public const int MaxCancelReasonLength = 200;
        public const int PageSize = 10;

        /// <summary>Độ dài cột LoanItems.Notes.</summary>
        private const int ItemNotesColumnLength = 500;

        /// <summary>Các giá trị lọc trạng thái phiếu hợp lệ ("Overdue" = phiếu còn sách quá hạn).</summary>
        public static readonly string[] LoanStatusFilters = { "Active", "Overdue", "Completed", "Cancelled" };

        private readonly ILoanRepository _repository;

        public LoanService(ILoanRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Tra cứu độc giả để lập phiếu: thông tin thẻ, sách đang mượn và các lý do không được mượn (R2–R6).
        /// Trả về null nếu không tìm thấy (R1).
        /// </summary>
        public async Task<MemberLoanInfoDTO?> GetMemberLoanInfoAsync(string? memberCode)
        {
            if (string.IsNullOrWhiteSpace(memberCode)) return null;

            var member = await _repository.GetMemberAsync(memberCode.Trim());
            if (member == null) return null;

            member.CurrentItems = (await _repository.ListBorrowingByMemberAsync(member.MemberId)).ToList();
            member.Blockers = CheckEligibility(member);
            return member;
        }

        /// <summary>Lập một phiếu mượn gồm một hoặc nhiều bản sao. Trả về LoanId của phiếu mới.</summary>
        public async Task<int> BorrowAsync(string? memberCode, string? barcodesText,
                                           DateTime? borrowDate, DateTime? dueDate, string? notes)
        {
            // --- Kiểm tra dữ liệu nhập ---
            if (string.IsNullOrWhiteSpace(memberCode))
                throw new BusinessRuleException("Vui lòng nhập mã độc giả.");

            var barcodes = ParseBarcodes(barcodesText);
            if (barcodes.Count == 0)
                throw new BusinessRuleException("Vui lòng nhập ít nhất một mã vạch sách.");

            if (borrowDate == null)
                throw new BusinessRuleException("Vui lòng nhập ngày mượn hợp lệ.");
            if (dueDate == null)
                throw new BusinessRuleException("Vui lòng nhập ngày dự kiến trả hợp lệ.");
            var borrowDay = borrowDate.Value.Date;
            var dueDay = dueDate.Value.Date;

            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            if (notes != null && notes.Length > MaxNotesLength)
                throw new BusinessRuleException($"Ghi chú không được vượt quá {MaxNotesLength} ký tự.");

            // --- R1–R6: điều kiện của độc giả ---
            var member = await GetMemberLoanInfoAsync(memberCode)
                         ?? throw new BusinessRuleException($"Không tìm thấy độc giả có mã \"{memberCode.Trim()}\".");

            if (!member.CanBorrow)
                throw new BusinessRuleException("Độc giả không đủ điều kiện mượn sách.", member.Blockers);

            if (barcodes.Count > member.RemainingSlots)
                throw new BusinessRuleException(
                    $"Độc giả đang mượn {member.BorrowingCount}/{member.MaxActiveLoans} cuốn, chỉ được mượn thêm " +
                    $"{member.RemainingSlots} cuốn nhưng phiếu có {barcodes.Count} mã vạch.");

            // --- D1–D5: ngày mượn, ngày dự kiến trả, số ngày mượn ---
            var dateErrors = CheckLoanDates(member, borrowDay, dueDay);
            if (dateErrors.Count > 0)
                throw new BusinessRuleException("Ngày mượn / ngày dự kiến trả không hợp lệ.", dateErrors);

            // --- R7–R10, D6: điều kiện của từng bản sao ---
            var copies = (await _repository.GetCopiesByBarcodesAsync(barcodes))
                .ToDictionary(c => c.Barcode, StringComparer.OrdinalIgnoreCase);
            var borrowingBookIds = member.CurrentItems.Select(x => x.BookId).ToHashSet();
            var bookInSlip = new Dictionary<int, string>();
            var errors = new List<string>();

            foreach (var code in barcodes)
            {
                if (!copies.TryGetValue(code, out var copy))
                {
                    errors.Add($"{code}: mã vạch không tồn tại.");
                    continue;
                }
                if (copy.CopyStatus != "Available")
                {
                    errors.Add($"{code}: bản sao \"{copy.Title}\" đang ở trạng thái \"{DisplayText.CopyStatus(copy.CopyStatus)}\".");
                    continue;
                }
                if (!copy.BookIsActive)
                {
                    errors.Add($"{code}: đầu sách \"{copy.Title}\" đã ngừng phục vụ.");
                    continue;
                }
                if (copy.LastReturnedAt.HasValue && borrowDay < copy.LastReturnedAt.Value.Date)
                {
                    errors.Add($"{code}: bản sao \"{copy.Title}\" đến ngày {copy.LastReturnedAt.Value:dd/MM/yyyy} mới được trả, " +
                               $"không thể ghi ngày mượn {borrowDay:dd/MM/yyyy}.");
                    continue;
                }
                if (borrowingBookIds.Contains(copy.BookId))
                {
                    errors.Add($"{code}: độc giả đang mượn một bản khác của \"{copy.Title}\".");
                    continue;
                }
                if (bookInSlip.TryGetValue(copy.BookId, out var other))
                {
                    errors.Add($"{code}: trùng đầu sách \"{copy.Title}\" với mã {other} trong cùng phiếu.");
                    continue;
                }
                bookInSlip[copy.BookId] = code;
            }

            if (errors.Count > 0)
                throw new BusinessRuleException("Không thể lập phiếu mượn.", errors);

            // --- Ghi phiếu (repository khóa dữ liệu và kiểm tra lại trong transaction) ---
            // Thủ thư chỉ nhập ngày; phần giờ lấy theo lúc lập phiếu (cột BorrowedAt lưu đến giây).
            var time = DateTime.Now.TimeOfDay;
            var borrowedAt = borrowDay.Add(new TimeSpan(time.Hours, time.Minutes, time.Seconds));
            var copyIds = barcodes.Select(b => copies[b].BookCopyId).ToList();
            return await _repository.CreateLoanAsync(member.MemberId, member.MaxActiveLoans, copyIds, borrowedAt, dueDay, notes);
        }

        /// <summary>Ngày trả muộn nhất được phép: ngày mượn + LoanPeriodDays, nhưng không quá ngày hết hạn thẻ (D3, D5).</summary>
        public static DateTime GetMaxDueDate(MemberLoanInfoDTO member, DateTime borrowDate)
        {
            var max = borrowDate.Date.AddDays(member.LoanPeriodDays);
            return member.ExpiredAt.HasValue && member.ExpiredAt.Value.Date < max ? member.ExpiredAt.Value.Date : max;
        }

        /// <summary>
        /// Ngày mượn sớm nhất được phép: không trước ngày đăng ký thẻ (D1), và không lùi quá LoanPeriodDays
        /// vì khi đó ngày trả tối đa đã nằm trong quá khứ (D3 + D4).
        /// </summary>
        public static DateTime GetMinBorrowDate(MemberLoanInfoDTO member)
        {
            var min = DateTime.Today.AddDays(-member.LoanPeriodDays);
            return member.RegisteredAt.Date > min ? member.RegisteredAt.Date : min;
        }

        /// <summary>Kiểm tra ngày mượn, ngày dự kiến trả và số ngày mượn (D1–D5). Danh sách rỗng = hợp lệ.</summary>
        private static List<string> CheckLoanDates(MemberLoanInfoDTO m, DateTime borrowDay, DateTime dueDay)
        {
            var errors = new List<string>();
            int days = (dueDay - borrowDay).Days;

            if (borrowDay > DateTime.Today)
                errors.Add("Ngày mượn không được sau ngày hôm nay.");
            if (borrowDay < m.RegisteredAt.Date)
                errors.Add($"Ngày mượn không được trước ngày đăng ký thẻ ({m.RegisteredAt:dd/MM/yyyy}).");

            if (days < 1)
                errors.Add("Ngày dự kiến trả phải sau ngày mượn ít nhất 1 ngày.");
            else if (days > m.LoanPeriodDays)
                errors.Add($"Số ngày mượn là {days} ngày, vượt quá {m.LoanPeriodDays} ngày cho phép của loại thẻ \"{m.TypeName}\".");

            if (dueDay < DateTime.Today)
                errors.Add("Ngày dự kiến trả không được trước ngày hôm nay.");
            if (m.ExpiredAt.HasValue && dueDay > m.ExpiredAt.Value.Date)
                errors.Add($"Ngày dự kiến trả không được sau ngày hết hạn thẻ ({m.ExpiredAt.Value:dd/MM/yyyy}).");

            return errors;
        }

        /// <summary>
        /// Tìm khi lập phiếu. Có bookId: các bản sao của đầu sách đó (lọc theo mã vạch).
        /// Không có bookId: bản sao khớp một phần mã vạch + đầu sách khớp tên / tác giả / ISBN;
        /// từ khóa rỗng thì chỉ trả về các đầu sách đầu danh sách.
        /// </summary>
        public async Task<LoanSearchResultDTO> SearchForLoanAsync(string? keyword, int? bookId)
        {
            keyword = keyword?.Trim() ?? "";
            var result = new LoanSearchResultDTO();
            if (bookId.HasValue || keyword.Length > 0)
                result.Copies = (await _repository.SearchCopiesForLoanAsync(keyword, bookId, bookId.HasValue ? 50 : 10))
                    .Select(ToLookup).ToList();
            if (!bookId.HasValue)
                result.Books = (await _repository.SearchBooksForLoanAsync(keyword, 20)).ToList();
            return result;
        }

        /// <summary>Kiểm tra nhanh một mã vạch vừa quét: có tồn tại không, có cho mượn được không (R7–R9).</summary>
        public async Task<CopyLookupDTO> LookupCopyAsync(string? barcode)
        {
            barcode = barcode?.Trim() ?? "";
            if (barcode.Length == 0)
                return new CopyLookupDTO { Message = "Vui lòng nhập mã vạch." };

            var copy = (await _repository.GetCopiesByBarcodesAsync(new[] { barcode })).FirstOrDefault();
            if (copy == null)
                return new CopyLookupDTO { Barcode = barcode, Message = $"Mã vạch \"{barcode}\" không tồn tại." };
            return ToLookup(copy);
        }

        private static CopyLookupDTO ToLookup(CopyForLoanDTO copy)
        {
            var result = new CopyLookupDTO
            {
                Found = true,
                Barcode = copy.Barcode,
                BookId = copy.BookId,
                Title = copy.Title,
                LocationName = copy.LocationName
            };
            if (copy.CopyStatus != "Available")
                result.Message = $"Bản sao đang ở trạng thái \"{DisplayText.CopyStatus(copy.CopyStatus)}\".";
            else if (!copy.BookIsActive)
                result.Message = "Đầu sách đã ngừng phục vụ.";
            else
                result.CanLend = true;
            return result;
        }

        public Task<LoanListDTO> ListLoansAsync(string? keyword, string? status, int page)
        {
            if (!LoanStatusFilters.Contains(status)) status = null;
            if (page < 1) page = 1;
            return _repository.ListLoansAsync(keyword?.Trim(), status, page, PageSize);
        }

        public Task<LoanDetailDTO?> GetLoanAsync(int loanId)
        {
            if (loanId <= 0) return Task.FromResult<LoanDetailDTO?>(null);
            return _repository.GetLoanAsync(loanId);
        }

        /// <summary>
        /// Thông tin cho form gia hạn: điều kiện chung (G1, G2) và điều kiện + hạn muộn nhất của từng cuốn (G3, G4).
        /// Null nếu phiếu không còn sách đang mượn.
        /// </summary>
        public async Task<RenewalInfoDTO?> GetRenewalInfoAsync(LoanDetailDTO loan)
        {
            var borrowing = loan.Items.Where(x => x.ItemStatus == "Borrowed").ToList();
            if (loan.Header.LoanStatus != "Active" || borrowing.Count == 0) return null;

            var member = await GetMemberLoanInfoAsync(loan.Header.MemberCode);
            if (member == null) return null;

            var info = new RenewalInfoDTO { MaxRenewals = member.MaxRenewals };
            if (member.MemberStatus != "Active")
                info.Blockers.Add($"Thẻ độc giả đang ở trạng thái \"{DisplayText.MemberStatus(member.MemberStatus)}\".");
            if (member.ExpiredAt.HasValue && member.ExpiredAt.Value.Date < DateTime.Today)
                info.Blockers.Add($"Thẻ độc giả đã hết hạn từ ngày {member.ExpiredAt.Value:dd/MM/yyyy}.");
            if (!member.TypeIsActive)
                info.Blockers.Add($"Loại độc giả \"{member.TypeName}\" đã ngừng áp dụng.");
            if (member.OverdueCount > 0)
                info.Blockers.Add($"Độc giả đang giữ {member.OverdueCount} cuốn quá hạn, cần trả trước khi gia hạn.");
            if (member.MaxRenewals <= 0)
                info.Blockers.Add($"Loại thẻ \"{member.TypeName}\" không được gia hạn.");

            foreach (var x in borrowing)
            {
                var item = new RenewalItemDTO { Item = x, MaxDueDate = GetMaxDueDate(member, x.DueAt) };
                if (x.RenewalCount >= member.MaxRenewals)
                    item.Blocker = "Đã hết lượt gia hạn";
                else if (item.MaxDueDate <= x.DueAt.Date)
                    item.Blocker = $"Thẻ hết hạn ngày {member.ExpiredAt:dd/MM/yyyy}";
                info.Items.Add(item);
            }
            return info;
        }

        /// <summary>Gia hạn các cuốn được chọn trong phiếu, mỗi cuốn một hạn trả mới (G1–G4).</summary>
        public async Task RenewLoanAsync(int loanId, int[]? loanItemIds, IDictionary<int, DateTime?>? dueDates)
        {
            var ids = (loanItemIds ?? Array.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0)
                throw new BusinessRuleException("Vui lòng chọn ít nhất một cuốn để gia hạn.");

            var loan = await GetLoanAsync(loanId) ?? throw new BusinessRuleException("Không tìm thấy phiếu mượn.");
            var info = await GetRenewalInfoAsync(loan)
                       ?? throw new BusinessRuleException("Phiếu không còn cuốn nào đang mượn để gia hạn.");
            if (info.Blockers.Count > 0)
                throw new BusinessRuleException("Không thể gia hạn.", info.Blockers);

            var errors = new List<string>();
            var changes = new List<RenewalChangeDTO>();
            foreach (var id in ids)
            {
                var row = info.Items.FirstOrDefault(x => x.Item.LoanItemId == id);
                if (row == null)
                {
                    errors.Add("Có cuốn được chọn không còn đang mượn trong phiếu này.");
                    continue;
                }

                var item = row.Item;
                if (row.Blocker != null)
                {
                    errors.Add($"{item.Barcode}: {row.Blocker}.");
                    continue;
                }
                if (dueDates == null || !dueDates.TryGetValue(id, out var value) || value == null)
                {
                    errors.Add($"{item.Barcode}: vui lòng nhập hạn trả mới hợp lệ.");
                    continue;
                }

                var due = value.Value.Date;
                if (due <= item.DueAt.Date)
                {
                    errors.Add($"{item.Barcode}: hạn trả mới phải sau hạn hiện tại ({item.DueAt:dd/MM/yyyy}).");
                    continue;
                }
                if (due > row.MaxDueDate)
                {
                    errors.Add($"{item.Barcode}: hạn trả mới không được sau ngày {row.MaxDueDate:dd/MM/yyyy}.");
                    continue;
                }

                // Mẫu câu này được LoanItemRowDTO.RenewalCount dùng để đếm số lần gia hạn.
                var entry = $"Gia hạn lần {item.RenewalCount + 1} ngày {DateTime.Today.ToString("dd'/'MM'/'yyyy")}: " +
                            $"{item.DueAt:dd/MM/yyyy} -> {due:dd/MM/yyyy}";
                var notes = string.IsNullOrEmpty(item.Notes) ? entry : item.Notes + " | " + entry;
                if (notes.Length > ItemNotesColumnLength)
                {
                    errors.Add($"{item.Barcode}: ghi chú đã đầy, không thể ghi thêm lần gia hạn.");
                    continue;
                }
                changes.Add(new RenewalChangeDTO { LoanItemId = id, NewDueDate = due, ExpectedNotes = item.Notes, NewNotes = notes });
            }
            if (errors.Count > 0)
                throw new BusinessRuleException("Không thể gia hạn.", errors);

            await _repository.RenewLoanItemsAsync(loanId, changes);
        }

        /// <summary>Hủy phiếu lập nhầm (chỉ phiếu trong ngày, chưa trả cuốn nào). Bắt buộc nhập lý do.</summary>
        public Task CancelLoanAsync(int loanId, string? reason)
        {
            if (loanId <= 0)
                throw new BusinessRuleException("Phiếu mượn không hợp lệ.");

            reason = reason?.Trim();
            if (string.IsNullOrEmpty(reason))
                throw new BusinessRuleException("Vui lòng nhập lý do hủy phiếu.");
            if (reason.Length > MaxCancelReasonLength)
                throw new BusinessRuleException($"Lý do hủy không được vượt quá {MaxCancelReasonLength} ký tự.");

            return _repository.CancelLoanAsync(loanId, reason);
        }

        /// <summary>Các lý do khiến độc giả KHÔNG được mượn thêm (R2–R6). Danh sách rỗng = được mượn.</summary>
        private static List<string> CheckEligibility(MemberLoanInfoDTO m)
        {
            var blockers = new List<string>();

            if (m.MemberStatus != "Active")
                blockers.Add($"Thẻ độc giả đang ở trạng thái \"{DisplayText.MemberStatus(m.MemberStatus)}\".");
            if (m.ExpiredAt.HasValue && m.ExpiredAt.Value.Date < DateTime.Today)
                blockers.Add($"Thẻ độc giả đã hết hạn từ ngày {m.ExpiredAt.Value:dd/MM/yyyy}.");
            else if (m.ExpiredAt.HasValue && m.ExpiredAt.Value.Date == DateTime.Today)
                blockers.Add("Thẻ độc giả hết hạn trong hôm nay, cần gia hạn thẻ trước khi mượn.");
            if (!m.TypeIsActive)
                blockers.Add($"Loại độc giả \"{m.TypeName}\" đã ngừng áp dụng.");
            if (m.OverdueCount > 0)
                blockers.Add($"Độc giả đang giữ {m.OverdueCount} cuốn quá hạn, cần trả trước khi mượn thêm.");
            if (m.RemainingSlots <= 0)
                blockers.Add($"Độc giả đã mượn đủ {m.MaxActiveLoans} cuốn theo quy định của loại thẻ.");

            return blockers;
        }

        /// <summary>Tách danh sách mã vạch (xuống dòng / dấu phẩy / chấm phẩy / tab), bỏ trống và bỏ trùng.</summary>
        private static List<string> ParseBarcodes(string? text) =>
            (text ?? "")
                .Split(new[] { '\r', '\n', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
    }
}
