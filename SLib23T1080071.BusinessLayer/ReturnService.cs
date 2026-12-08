using System;
using System.Linq;
using System.Threading.Tasks;
using SLib23T1080001.DataLayer.Interfaces;

namespace SLib23T1080001.BusinessLayer
{
    public class ReturnService
    {
        private readonly IReturnRepository _repository;

        public ReturnService(IReturnRepository repository)
        {
            _repository = repository;
        }

        public Task ReturnAsync(int loanItemId, string condition)
        {
            var valid = new[] { "New", "Good", "Fair", "Damaged" };
            if (loanItemId <= 0 || !valid.Contains(condition))
                throw new Exception("Dữ liệu trả sách không hợp lệ.");

            return _repository.ReturnAsync(loanItemId, condition);
        }
    }
}