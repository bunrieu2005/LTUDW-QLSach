using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class LocationService
    {
        private readonly ILocationRepository _locationRepository;

        public LocationService(ILocationRepository locationRepository)
        {
            _locationRepository = locationRepository
                ?? throw new Exception("LocationRepository không được để trống.");
        }

        public async Task<IEnumerable<Location>> ListAsync()
        {
            return await _locationRepository.ListAsync();
        }

        public async Task<Location> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí không hợp lệ.");

            var location = await _locationRepository.GetAsync(id);
            if (location == null)
                throw new Exception("Không tìm thấy vị trí.");

            return location;
        }

        public async Task<int> AddAsync(Location location)
        {
            ValidateLocation(location);

            location.LocationCode = location.LocationCode.Trim();
            location.LocationName = location.LocationName.Trim();

            return await _locationRepository.AddAsync(location);
        }

        public async Task<bool> UpdateAsync(Location location)
        {
            ValidateLocation(location);

            if (location.LocationId <= 0)
                throw new Exception("Mã vị trí không hợp lệ.");

            location.LocationCode = location.LocationCode.Trim();
            location.LocationName = location.LocationName.Trim();

            var existingLocation = await _locationRepository.GetAsync(location.LocationId);
            if (existingLocation == null)
                throw new Exception("Không tìm thấy vị trí cần cập nhật.");

            bool result = await _locationRepository.UpdateAsync(location);
            if (!result)
                throw new Exception("Cập nhật vị trí thất bại.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí không hợp lệ.");

            var location = await _locationRepository.GetAsync(id);
            if (location == null)
                throw new Exception("Không tìm thấy vị trí cần xóa.");

            bool inUsed = await _locationRepository.InUsedAsync(id);
            if (inUsed)
                throw new Exception("Không thể xóa vị trí vì đang chứa cuốn sách (BookCopy).");

            bool result = await _locationRepository.DeleteAsync(id);
            if (!result)
                throw new Exception("Xóa vị trí thất bại.");

            return true;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã vị trí không hợp lệ.");

            var location = await _locationRepository.GetAsync(id);
            if (location == null)
                throw new Exception("Không tìm thấy vị trí.");

            return await _locationRepository.InUsedAsync(id);
        }

        private static void ValidateLocation(Location location)
        {
            if (location == null)
                throw new Exception("Thông tin vị trí không được để trống.");

            if (string.IsNullOrWhiteSpace(location.LocationCode))
                throw new Exception("Mã vị trí không được để trống.");

            if (location.LocationCode.Trim().Length > 30)
                throw new Exception("Mã vị trí không được vượt quá 30 ký tự.");

            if (string.IsNullOrWhiteSpace(location.LocationName))
                throw new Exception("Tên vị trí không được để trống.");

            if (location.LocationName.Trim().Length > 150)
                throw new Exception("Tên vị trí không được vượt quá 150 ký tự.");
        }
    }
}