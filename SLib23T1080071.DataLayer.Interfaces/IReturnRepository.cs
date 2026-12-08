using System.Threading.Tasks;

namespace SLib23T1080001.DataLayer.Interfaces
{
    public interface IReturnRepository
    {
        Task ReturnAsync(int loanItemId, string condition);
    }
}