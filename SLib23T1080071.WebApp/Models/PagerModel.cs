namespace SLib23T1080001.WebApp.Models
{
    /// <summary>Dữ liệu cho partial _Pager (thanh phân trang dùng chung).</summary>
    public class PagerModel
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }

        /// <summary>Tên đối tượng hiển thị, ví dụ "phiếu", "cuốn".</summary>
        public string ItemName { get; set; } = "";

        /// <summary>id của khối danh sách, để chuyển trang xong vẫn đứng ở danh sách.</summary>
        public string Fragment { get; set; } = "";

        /// <summary>Các điều kiện lọc cần giữ lại khi chuyển trang.</summary>
        public Dictionary<string, object?> Filters { get; set; } = new();

        public int FirstItem => TotalCount == 0 ? 0 : (Page - 1) * PageSize + 1;
        public int LastItem => Math.Min(Page * PageSize, TotalCount);
    }
}
