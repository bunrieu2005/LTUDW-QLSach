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
    public class LocationController : Controller
    {
        private readonly LocationService _locationService;
        private readonly ILogger<LocationController> _logger;

        public LocationController(LocationService locationService, ILogger<LocationController> logger)
        {
            _locationService = locationService;
            _logger = logger;
        }

        // GET: Location
        public async Task<IActionResult> Index(string? searchTerm)
        {
            try
            {
                var locations = await _locationService.ListAsync();

                if (!string.IsNullOrWhiteSpace(searchTerm))
                {
                    searchTerm = searchTerm.Trim().ToLower();
                    locations = locations.Where(l =>
                        (!string.IsNullOrEmpty(l.LocationCode) && l.LocationCode.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.LocationName) && l.LocationName.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.Floor) && l.Floor.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.Room) && l.Room.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.Shelf) && l.Shelf.ToLower().Contains(searchTerm)) ||
                        (!string.IsNullOrEmpty(l.Description) && l.Description.ToLower().Contains(searchTerm))
                    );
                }

                return View(locations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách nơi lưu trữ sách. Từ khóa tìm kiếm: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Location>());
            }
        }

        // GET: Location/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nơi lưu trữ sách mới";
            var model = new Location()
            {
                LocationId = 0,
                IsActive = true
            };
            return View("Edit", model);
        }

        // GET: Location/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin nơi lưu trữ sách";
                var model = await _locationService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin nơi lưu trữ sách có ID = {LocationId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin nơi lưu trữ sách. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Location/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Location data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.LocationCode))
                ModelState.AddModelError(nameof(data.LocationCode), "Mã vị trí không được để trống");

            if (string.IsNullOrWhiteSpace(data.LocationName))
                ModelState.AddModelError(nameof(data.LocationName), "Tên nơi lưu trữ không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.LocationId == 0 ? "Bổ sung nơi lưu trữ sách mới" : "Cập nhật thông tin nơi lưu trữ sách";
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                if (data.LocationId == 0)
                {
                    await _locationService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung nơi lưu trữ sách mới thành công!";
                }
                else
                {
                    await _locationService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin nơi lưu trữ sách thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu nơi lưu trữ sách. LocationId = {LocationId}, LocationCode = {LocationCode}", data.LocationId, data.LocationCode);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.LocationId == 0 ? "Bổ sung nơi lưu trữ sách mới" : "Cập nhật thông tin nơi lưu trữ sách";
                return View("Edit", data);
            }
        }

        // GET & POST: Location/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _locationService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa nơi lưu trữ sách thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _locationService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa nơi lưu trữ sách có ID = {LocationId}", id);
                TempData["ErrorMessage"] = "Không thể xóa nơi lưu trữ sách này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}