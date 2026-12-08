using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SLib23T1080001.BusinessLayer;
using SLib23T1080001.Models.Entities;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SLib23T1080001.WebApp.Controllers
{
    [Authorize]
    public class PublisherController : Controller
    {
        private readonly PublisherService _publisherService;
        private readonly ILogger<PublisherController> _logger;

        public PublisherController(PublisherService publisherService, ILogger<PublisherController> logger)
        {
            _publisherService = publisherService;
            _logger = logger;
        }

        // GET: Publisher
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var publishers = await _publisherService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    publishers = publishers.Where(p =>
                        (!string.IsNullOrEmpty(p.PublisherName) && p.PublisherName.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(p.Address) && p.Address.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(p.Phone) && p.Phone.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(p.Email) && p.Email.ToLower().Contains(searchTerm))
                    );
                }

                return View(publishers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách nhà xuất bản. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Publisher>());
            }
        }

        // GET: Publisher/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà xuất bản mới";
            var model = new Publisher()
            {
                PublisherId = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: Publisher/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin nhà xuất bản";
                var model = await _publisherService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin nhà xuất bản có ID = {PublisherId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin nhà xuất bản. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Publisher/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Publisher data)
        {
            if (string.IsNullOrWhiteSpace(data.PublisherName))
                ModelState.AddModelError(nameof(data.PublisherName), "Tên nhà xuất bản không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PublisherId == 0 ? "Bổ sung nhà xuất bản mới" : "Cập nhật thông tin nhà xuất bản";
                return View("Edit", data);
            }

            try
            {
                if (data.PublisherId == 0)
                {
                    await _publisherService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung nhà xuất bản mới thành công!";
                }
                else
                {
                    await _publisherService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin nhà xuất bản thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu nhà xuất bản. PublisherId = {PublisherId}, PublisherName = {PublisherName}", data.PublisherId, data.PublisherName);

                // Đưa lỗi chung vào ModelState để hiển thị tại asp-validation-summary="ModelOnly"
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");

                ViewBag.Title = data.PublisherId == 0 ? "Bổ sung nhà xuất bản mới" : "Cập nhật thông tin nhà xuất bản";
                return View("Edit", data);
            }
        }

        // GET & POST: Publisher/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _publisherService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa nhà xuất bản thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _publisherService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa nhà xuất bản có ID = {PublisherId}", id);
                TempData["ErrorMessage"] = "Không thể xóa nhà xuất bản này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}