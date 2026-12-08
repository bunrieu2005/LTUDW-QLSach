using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize]
    public class AuthorController : Controller
    {
        private readonly AuthorService _authorService;
        private readonly ILogger<AuthorController> _logger;

        // Tiêm ILogger vào Constructor để ghi log hệ thống
        public AuthorController(AuthorService authorService, ILogger<AuthorController> logger)
        {
            _authorService = authorService;
            _logger = logger;
        }

        // GET: Author
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var authors = await _authorService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    authors = authors.Where(a =>
                        (!string.IsNullOrEmpty(a.AuthorName) && a.AuthorName.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(a.Biography) && a.Biography.ToLower().Contains(searchTerm))
                    );
                }

                return View(authors);
            }
            catch (Exception ex)
            {
                // Ghi log chi tiết lỗi cho Dev xem
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách tác giả. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);

                // Hiển thị thông báo an toàn cho người dùng
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Author>());
            }
        }

        // GET: Author/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung tác giả mới";
            var model = new Author()
            {
                AuthorId = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: Author/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin tác giả";
                var model = await _authorService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin tác giả có ID = {AuthorId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin tác giả. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Author/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Author data)
        {
            if (string.IsNullOrWhiteSpace(data.AuthorName))
                ModelState.AddModelError(nameof(data.AuthorName), "Tên tác giả không được để trống");

            if (data.BirthDate.HasValue && data.BirthDate.Value > DateTime.Today)
                ModelState.AddModelError(nameof(data.BirthDate), "Ngày sinh phải trước ngày hôm nay");

            if (data.DeathDate.HasValue)
            {
                if (data.DeathDate.Value > DateTime.Today)
                    ModelState.AddModelError(nameof(data.DeathDate), "Ngày mất không được lớn hơn ngày hôm nay");
                else if (data.BirthDate.HasValue && data.DeathDate.Value < data.BirthDate.Value)
                    ModelState.AddModelError(nameof(data.DeathDate), "Ngày mất phải sau ngày sinh");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AuthorId == 0 ? "Bổ sung tác giả mới" : "Cập nhật thông tin tác giả";
                return View("Edit", data);
            }

            try
            {
                if (data.AuthorId == 0)
                {
                    await _authorService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung tác giả mới thành công!";
                }
                else
                {
                    await _authorService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin tác giả thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu tác giả. AuthorId = {AuthorId}, AuthorName = {AuthorName}", data.AuthorId, data.AuthorName);

                // Đưa lỗi chung vào ModelState để hiển thị tại asp-validation-summary="ModelOnly"
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");

                ViewBag.Title = data.AuthorId == 0 ? "Bổ sung tác giả mới" : "Cập nhật thông tin tác giả";
                return View("Edit", data);
            }
        }

        // GET & POST: Author/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _authorService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa tác giả thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _authorService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                // Ghi log lỗi chi tiết (thường do vướng khóa ngoại Foreign Key khi tác giả đã có sách)
                _logger.LogError(ex, "Lỗi xảy ra khi xóa tác giả có ID = {AuthorId}", id);

                // Thông báo thân thiện cho người dùng
                TempData["ErrorMessage"] = "Không thể xóa tác giả này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}