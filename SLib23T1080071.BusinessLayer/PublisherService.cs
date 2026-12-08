using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.BusinessLayer
{
    public class PublisherService
    {
        private readonly IPublisherRepository _publisherRepository;

        public PublisherService(IPublisherRepository publisherRepository)
        {
            _publisherRepository = publisherRepository
                ?? throw new Exception("PublisherRepository không được để trống.");
        }

        public async Task<IEnumerable<Publisher>> ListAsync()
        {
            return await _publisherRepository.ListAsync();
        }

        public async Task<Publisher> GetAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản không hợp lệ.");

            var publisher = await _publisherRepository.GetAsync(id);
            if (publisher == null)
                throw new Exception("Không tìm thấy nhà xuất bản.");

            return publisher;
        }

        public async Task<int> AddAsync(Publisher publisher)
        {
            ValidatePublisher(publisher);

            publisher.PublisherName = publisher.PublisherName.Trim();

            return await _publisherRepository.AddAsync(publisher);
        }

        public async Task<bool> UpdateAsync(Publisher publisher)
        {
            ValidatePublisher(publisher);

            if (publisher.PublisherId <= 0)
                throw new Exception("Mã nhà xuất bản không hợp lệ.");

            publisher.PublisherName = publisher.PublisherName.Trim();

            var existingPublisher = await _publisherRepository.GetAsync(publisher.PublisherId);
            if (existingPublisher == null)
                throw new Exception("Không tìm thấy nhà xuất bản cần cập nhật.");

            bool result = await _publisherRepository.UpdateAsync(publisher);
            if (!result)
                throw new Exception("Cập nhật nhà xuất bản thất bại.");

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản không hợp lệ.");

            var publisher = await _publisherRepository.GetAsync(id);
            if (publisher == null)
                throw new Exception("Không tìm thấy nhà xuất bản cần xóa.");

            bool inUsed = await _publisherRepository.InUsedAsync(id);
            if (inUsed)
                throw new Exception("Không thể xóa nhà xuất bản vì đang được sử dụng trong sách.");

            bool result = await _publisherRepository.DeleteAsync(id);
            if (!result)
                throw new Exception("Xóa nhà xuất bản thất bại.");

            return true;
        }

        public async Task<bool> InUsedAsync(int id)
        {
            if (id <= 0)
                throw new Exception("Mã nhà xuất bản không hợp lệ.");

            var publisher = await _publisherRepository.GetAsync(id);
            if (publisher == null)
                throw new Exception("Không tìm thấy nhà xuất bản.");

            return await _publisherRepository.InUsedAsync(id);
        }

        private static void ValidatePublisher(Publisher publisher)
        {
            if (publisher == null)
                throw new Exception("Thông tin nhà xuất bản không được để trống.");

            if (string.IsNullOrWhiteSpace(publisher.PublisherName))
                throw new Exception("Tên nhà xuất bản không được để trống.");

            if (publisher.PublisherName.Trim().Length > 200)
                throw new Exception("Tên nhà xuất bản không được vượt quá 200 ký tự.");

            if (!string.IsNullOrEmpty(publisher.Phone) && publisher.Phone.Length > 20)
                throw new Exception("Số điện thoại không được vượt quá 20 ký tự.");

            if (!string.IsNullOrEmpty(publisher.Email) && publisher.Email.Length > 254)
                throw new Exception("Email không được vượt quá 254 ký tự.");
        }
    }
}