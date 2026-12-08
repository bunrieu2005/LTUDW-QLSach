using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.WebApp.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "admin")]
    public class BookController : Controller
    {
        private readonly BookService _bookService;
        private readonly AuthorService _authorService;
        private readonly CategoryService _categoryService;
        private readonly PublisherService _publisherService;
        private readonly LanguageService _languageService;
        private readonly ILogger<BookController> _logger;

        public BookController(
            BookService bookService,
            AuthorService authorService,
            CategoryService categoryService,
            PublisherService publisherService,
            LanguageService languageService,
            ILogger<BookController> logger)
        {
            _bookService = bookService;
            _authorService = authorService;
            _categoryService = categoryService;
            _publisherService = publisherService;
            _languageService = languageService;
            _logger = logger;
        }

        private async Task LoadFilterDropdownsAsync(int? categoryId = null, int? publisherId = null, int? languageId = null)
        {
            var categories = await _categoryService.ListAsync();
            var publishers = await _publisherService.ListAsync();
            var languages = await _languageService.ListAsync();

            ViewBag.Categories = new SelectList(
                categories.Where(c => c.IsActive), "CategoryId", "CategoryName", categoryId);
            ViewBag.Publishers = new SelectList(
                publishers.Where(p => p.IsActive), "PublisherId", "PublisherName", publisherId);
            ViewBag.Languages = new SelectList(
                languages.Where(l => l.IsActive), "LanguageId", "LanguageName", languageId);
        }

        private async Task LoadEditFormDataAsync(Book book, List<int>? selectedAuthorIds = null, List<int>? selectedCategoryIds = null)
        {
            await LoadFilterDropdownsAsync(null, book.PublisherId, book.LanguageId);

            var allAuthors = (await _authorService.ListAsync()).Where(a => a.IsActive).ToList();
            var allCategories = (await _categoryService.ListAsync()).Where(c => c.IsActive).ToList();

            selectedAuthorIds ??= await _bookService.GetBookAuthorIdsAsync(book.BookId);
            selectedCategoryIds ??= await _bookService.GetBookCategoryIdsAsync(book.BookId);

            ViewBag.SelectedAuthors = selectedAuthorIds
                .Select(id => allAuthors.FirstOrDefault(a => a.AuthorId == id))
                .Where(a => a != null)
                .ToList();
            ViewBag.AvailableAuthors = allAuthors
                .Where(a => !selectedAuthorIds.Contains(a.AuthorId))
                .OrderBy(a => a.AuthorName)
                .ToList();

            ViewBag.SelectedCategories = allCategories
                .Where(c => selectedCategoryIds.Contains(c.CategoryId))
                .OrderBy(c => c.CategoryName)
                .ToList();
            ViewBag.AvailableCategories = allCategories
                .Where(c => !selectedCategoryIds.Contains(c.CategoryId))
                .OrderBy(c => c.CategoryName)
                .ToList();
        }

        // =========================================================================
        // VIEW 1: DANH SÁCH & TÌM KIẾM ĐẦU SÁCH
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, int? categoryId, int? publisherId, int? languageId, int page = 1)
        {
            try
            {
                int pageSize = 10;
                var (books, totalCount) = await _bookService.SearchAsync(
                    searchTerm, categoryId, publisherId, languageId, page, pageSize);

                await LoadFilterDropdownsAsync(categoryId, publisherId, languageId);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.CategoryId = categoryId;
                ViewBag.PublisherId = publisherId;
                ViewBag.LanguageId = languageId;
                ViewBag.CurrentPage = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return View(books);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách đầu sách.");
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                await LoadFilterDropdownsAsync();
                return View(Enumerable.Empty<BookDTO>());
            }
        }

        // =========================================================================
        // VIEW 2: BỔ SUNG ĐẦU SÁCH MỚI
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            try
            {
                await LoadFilterDropdownsAsync(null, null, null);
                return View(new Book());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi mở trang bổ sung đầu sách mới.");
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Book data, string saveAction)
        {
            if (string.IsNullOrWhiteSpace(data.Title))
                ModelState.AddModelError(nameof(data.Title), "Tên sách không được để trống.");

            if (data.PublicationYear.HasValue && (data.PublicationYear < 1000 || data.PublicationYear > 9999))
                ModelState.AddModelError(nameof(data.PublicationYear), "Năm xuất bản phải từ 1000 đến 9999.");

            if (data.PageCount.HasValue && data.PageCount <= 0)
                ModelState.AddModelError(nameof(data.PageCount), "Số trang phải lớn hơn 0.");

            if (!ModelState.IsValid)
            {
                await LoadFilterDropdownsAsync(null, data.PublisherId, data.LanguageId);
                return View(data);
            }

            try
            {
                data.Title = data.Title.Trim();
                int newBookId = await _bookService.AddAsync(data);

                if (saveAction == "saveAndEdit")
                {
                    TempData["SuccessMessage"] = "Bổ sung đầu sách thành công! Tiếp tục cập nhật thông tin chi tiết, tác giả và phân loại.";
                    return RedirectToAction("Edit", new { id = newBookId });
                }

                TempData["SuccessMessage"] = $"Đã lưu đầu sách \"{data.Title}\" thành công! Tiếp tục nhập sách mới.";
                return RedirectToAction("Create");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu đầu sách mới: {Title}", data.Title);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                await LoadFilterDropdownsAsync(null, data.PublisherId, data.LanguageId);
                return View(data);
            }
        }

        // =========================================================================
        // VIEW 3: CẬP NHẬT ĐẦU SÁCH (FULL THÔNG TIN + TÁC GIẢ + PHÂN LOẠI)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var book = await _bookService.GetAsync(id);
                if (book == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin đầu sách yêu cầu.";
                    return RedirectToAction("Index");
                }

                await LoadEditFormDataAsync(book);
                return View(book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải trang cập nhật đầu sách ID: {BookId}", id);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BookDTO data, List<int> SelectedAuthorIds, List<int> SelectedCategoryIds)
        {
            if (string.IsNullOrWhiteSpace(data.Title))
                ModelState.AddModelError(nameof(data.Title), "Tên sách không được để trống.");

            if (data.PublicationYear.HasValue && (data.PublicationYear < 1000 || data.PublicationYear > 9999))
                ModelState.AddModelError(nameof(data.PublicationYear), "Năm xuất bản phải từ 1000 đến 9999.");

            if (data.PageCount.HasValue && data.PageCount <= 0)
                ModelState.AddModelError(nameof(data.PageCount), "Số trang phải lớn hơn 0.");

            if (!ModelState.IsValid)
            {
                await LoadEditFormDataAsync(data, SelectedAuthorIds, SelectedCategoryIds);
                return View(data);
            }

            try
            {
                data.Title = data.Title.Trim();
                data.ISBN = string.IsNullOrWhiteSpace(data.ISBN) ? null : data.ISBN.Trim();
                data.Subtitle = string.IsNullOrWhiteSpace(data.Subtitle) ? null : data.Subtitle.Trim();
                data.Edition = string.IsNullOrWhiteSpace(data.Edition) ? null : data.Edition.Trim();
                data.CoverImagePath = string.IsNullOrWhiteSpace(data.CoverImagePath) ? null : data.CoverImagePath.Trim();

                await _bookService.UpdateFullAsync(
                    data,
                    SelectedAuthorIds ?? new List<int>(),
                    SelectedCategoryIds ?? new List<int>());

                TempData["SuccessMessage"] = $"Cập nhật đầu sách \"{data.Title}\" thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi cập nhật đầu sách ID: {BookId}", data.BookId);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu (vui lòng kiểm tra trùng mã ISBN).");
                await LoadEditFormDataAsync(data, SelectedAuthorIds, SelectedCategoryIds);
                return View(data);
            }
        }

        // AJAX: Thêm nhanh tác giả mới ngay trên màn hình Edit
        [HttpPost]
        public async Task<IActionResult> QuickAddAuthor([FromBody] string authorName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(authorName))
                    return BadRequest(new { success = false, message = "Tên tác giả không được để trống." });

                var newAuthor = new Author
                {
                    AuthorName = authorName.Trim(),
                    IsActive = true
                };
                int newId = await _authorService.AddAsync(newAuthor);
                return Json(new { success = true, authorId = newId, authorName = newAuthor.AuthorName });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thêm nhanh tác giả: {AuthorName}", authorName);
                return StatusCode(500, new { success = false, message = "Không thể thêm nhanh tác giả lúc này." });
            }
        }

        // =========================================================================
        // VIEW 4: XÓA MỀM ĐẦU SÁCH (ĐÁNH DẤU IsActive = false)
        // =========================================================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var book = await _bookService.GetAsync(id);
                if (book == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin đầu sách cần ngừng sử dụng.";
                    return RedirectToAction("Index");
                }

                return View(book);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi mở trang xác nhận xóa mềm đầu sách ID: {BookId}", id);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                bool deleted = await _bookService.SoftDeleteAsync(id);
                if (deleted)
                    TempData["SuccessMessage"] = "Đã ngừng sử dụng (xóa mềm) đầu sách thành công!";
                else
                    TempData["ErrorMessage"] = "Không thể cập nhật trạng thái đầu sách. Vui lòng thử lại!";

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa mềm đầu sách ID: {BookId}", id);
                TempData["ErrorMessage"] = "Hệ thống gặp sự cố trong quá trình xử lý yêu cầu. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }
    }
}