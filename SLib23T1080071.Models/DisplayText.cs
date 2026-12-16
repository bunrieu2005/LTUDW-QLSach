namespace SLib23T1080001.Models
{
    /// <summary>Chuyển các giá trị trạng thái lưu trong CSDL sang tiếng Việt để hiển thị.</summary>
    public static class DisplayText
    {
        public static string MemberStatus(string? s) => s switch
        {
            "Active" => "Hoạt động",
            "Suspended" => "Tạm khóa",
            "Expired" => "Hết hạn",
            "Closed" => "Đã đóng",
            _ => s ?? ""
        };

        public static string CopyStatus(string? s) => s switch
        {
            "Available" => "Sẵn sàng",
            "OnLoan" => "Đang được mượn",
            "Reserved" => "Đã giữ chỗ",
            "Lost" => "Đã mất",
            "Withdrawn" => "Đã thanh lý",
            _ => s ?? ""
        };

        public static string ItemStatus(string? s) => s switch
        {
            "Borrowed" => "Đang mượn",
            "Returned" => "Đã trả",
            "Lost" => "Báo mất",
            _ => s ?? ""
        };

        public static string LoanStatus(string? s) => s switch
        {
            "Active" => "Đang mượn",
            "Completed" => "Hoàn tất",
            "Cancelled" => "Đã hủy",
            "Overdue" => "Có sách quá hạn",
            _ => s ?? ""
        };

        public static string Condition(string? s) => s switch
        {
            "New" => "Mới",
            "Good" => "Tốt",
            "Fair" => "Khá",
            "Damaged" => "Hư hỏng",
            _ => s ?? ""
        };
    }
}
