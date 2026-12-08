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
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "admin")]
    public class EmployeeController : Controller
    {
        private readonly EmployeeService _employeeService;
        private readonly ILogger<EmployeeController> _logger;

        public EmployeeController(EmployeeService employeeService, ILogger<EmployeeController> logger)
        {
            _employeeService = employeeService;
            _logger = logger;
        }

        // GET: Employee
        public async Task<IActionResult> Index(string? searchTerm, bool? isWorking, int page = 1)
        {
            try
            {
                int pageSize = 10;
                var (employees, totalCount) = await _employeeService.SearchAsync(searchTerm, isWorking, page, pageSize);

                ViewBag.SearchTerm = searchTerm;
                ViewBag.IsWorking = isWorking;
                ViewBag.CurrentPage = page;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;
                ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);

                return View(employees);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi tải danh sách nhân viên. Từ khóa: {SearchTerm}", searchTerm);
                TempData["ErrorMessage"] = "Hệ thống hiện đang bận hoặc gặp sự cố khi tải dữ liệu. Vui lòng thử lại sau!";
                return View(Enumerable.Empty<Employee>());
            }
        }

        // GET: Employee/Create
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên mới";
            var model = new Employee()
            {
                EmployeeId = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                ViewBag.Title = "Cập nhật thông tin nhân viên";
                var model = await _employeeService.GetAsync(id);
                if (model == null)
                    return RedirectToAction("Index");

                // Không đổ mật khẩu cũ ra form Edit
                model.Password = string.Empty;
                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lấy thông tin nhân viên có ID = {EmployeeId} để chỉnh sửa.", id);
                TempData["ErrorMessage"] = "Không thể tải thông tin nhân viên. Vui lòng thử lại sau!";
                return RedirectToAction("Index");
            }
        }

        // POST: Employee/SaveData
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Employee data)
        {
            // 1. Kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.LastName))
                ModelState.AddModelError(nameof(data.LastName), "Họ đệm nhân viên không được để trống");

            if (string.IsNullOrWhiteSpace(data.FirstName))
                ModelState.AddModelError(nameof(data.FirstName), "Tên nhân viên không được để trống");

            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Email nhân viên không được để trống");
            else if (await _employeeService.IsEmailExistsAsync(data.Email.Trim(), data.EmployeeId))
                ModelState.AddModelError(nameof(data.Email), "Địa chỉ email này đã được sử dụng cho nhân viên khác");

            if (data.DateOfBirth.HasValue && data.DateOfBirth.Value > DateTime.Today)
                ModelState.AddModelError(nameof(data.DateOfBirth), "Ngày sinh phải trước ngày hôm nay");

            if (data.EmployeeId == 0 && string.IsNullOrWhiteSpace(data.Password))
                ModelState.AddModelError(nameof(data.Password), "Vui lòng nhập mật khẩu khởi tạo cho nhân viên mới");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.EmployeeId == 0 ? "Bổ sung nhân viên mới" : "Cập nhật thông tin nhân viên";
                return View("Edit", data);
            }

            // 2. Lưu dữ liệu xuống DB
            try
            {
                data.LastName = data.LastName.Trim();
                data.FirstName = data.FirstName.Trim();
                data.Email = data.Email.Trim();

                if (data.EmployeeId == 0)
                {
                    await _employeeService.AddAsync(data);
                    TempData["SuccessMessage"] = "Bổ sung nhân viên mới thành công!";
                }
                else
                {
                    await _employeeService.UpdateAsync(data);
                    TempData["SuccessMessage"] = "Cập nhật thông tin nhân viên thành công!";
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi lưu dữ liệu nhân viên. EmployeeId = {EmployeeId}, Email = {Email}", data.EmployeeId, data.Email);
                ModelState.AddModelError(string.Empty, "Hệ thống gặp sự cố trong quá trình lưu dữ liệu. Vui lòng thử lại sau!");
                ViewBag.Title = data.EmployeeId == 0 ? "Bổ sung nhân viên mới" : "Cập nhật thông tin nhân viên";
                return View("Edit", data);
            }
        }

        // GET & POST: Employee/Delete/5
        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (HttpMethods.IsPost(Request.Method))
                {
                    await _employeeService.DeleteAsync(id);
                    TempData["SuccessMessage"] = "Xóa nhân viên thành công!";
                    return RedirectToAction("Index");
                }

                var model = await _employeeService.GetAsync(id);
                if (model == null)
                {
                    return RedirectToAction("Index");
                }

                return View("Delete", model);
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xảy ra khi xóa nhân viên có ID = {EmployeeId}", id);
                TempData["ErrorMessage"] = "Không thể xóa nhân viên này (dữ liệu có thể đang được sử dụng ở mục khác hoặc hệ thống đang bận).";
                return RedirectToAction("Index");
            }
        }
    }
}