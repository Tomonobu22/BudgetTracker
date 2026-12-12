using BudgetTracker.Core.DTOs;

namespace BudgetTracker.Core.Services.Interfaces
{
    public interface IIncomeAppService
    {
        Task<IEnumerable<IncomeDto>> GetAllByUserAsync(string userId);
        Task<PagedResultDto<IncomeDto>> GetPagedByUserAsync(string userId, PagingRequestDto request, IncomeFilterDto? filter = null);
        Task<List<IncomeDto>> GetIncomesByImportIdAsync(int importId, string userId);
        Task CreateAsync(IncomeDto dto, string userId);
        Task CreateForDatesAsync(IncomeDto dto, IEnumerable<DateTime> dates, string userId);
        Task<IncomeDto> GetByIdAsync(int id, string userId);
        Task UpdateAsync(IncomeDto dto, string userId);
        Task DeleteAsync(int id, string userId);
        Task AddAsync(IncomeDto dto, string userId);
        Task<bool> HasIncomesWithTagAsync(int tagId);
    }
}
