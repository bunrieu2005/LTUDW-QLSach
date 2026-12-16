using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SLib23T1080001.Models;

namespace SLib23T1080001.WebApp;

/// <summary>
/// Thông báo hiển thị một lần sau khi redirect (lưu trong TempData), được render bởi partial _FlashMessages.
/// Nhiều dòng được nối bằng ký tự xuống dòng; dòng đầu là tiêu đề, các dòng sau là danh sách chi tiết.
/// </summary>
public static class FlashMessages
{
    public const string SuccessKey = "SuccessMessage";
    public const string WarningKey = "WarningMessage";
    public const string ErrorKey = "ErrorMessage";

    public static void SetSuccess(this ITempDataDictionary tempData, string message) => tempData[SuccessKey] = message;

    public static void SetWarning(this ITempDataDictionary tempData, string message) => tempData[WarningKey] = message;

    /// <summary>
    /// Lỗi nghiệp vụ (BusinessRuleException) -> hiển thị nguyên văn kèm danh sách chi tiết.
    /// Lỗi khác (lỗi hệ thống) -> ghi log và hiển thị thông báo chung.
    /// </summary>
    public static void SetError(this ITempDataDictionary tempData, Exception ex, ILogger logger)
    {
        if (ex is BusinessRuleException rule)
        {
            var lines = new List<string> { rule.Message };
            lines.AddRange(rule.Errors.Where(e => e != rule.Message));
            tempData[ErrorKey] = string.Join("\n", lines);
        }
        else
        {
            logger.LogError(ex, "Lỗi hệ thống khi xử lý nghiệp vụ mượn/trả");
            tempData[ErrorKey] = "Có lỗi hệ thống, thao tác chưa được thực hiện. Chi tiết: " + ex.Message;
        }
    }
}
