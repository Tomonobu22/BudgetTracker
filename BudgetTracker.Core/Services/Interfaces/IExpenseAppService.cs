using BudgetTracker.Core.DTOs;

namespace BudgetTracker.Core.Services.Interfaces
{
    public interface IExpenseAppService
    {
        Task<PagedResultDto<ExpenseDto>> GetPagedByUserAsync(string userId, PagingRequestDto request, ExpenseFilterDto? filter = null);
        Task<IEnumerable<ExpenseDto>> GetAllByUserAsync(string userId);
        Task<List<ExpenseDto>> GetExpensesByImportIdAsync(int importId, string userId);
        Task<ExpenseDto> GetByIdAsync(int id, string userId);
        Task CreateAsync(ExpenseDto expense, string userId);
        Task CreateForDatesAsync(ExpenseDto expense, IEnumerable<DateTime> dates, string userId);
        Task UpdateAsync(ExpenseDto  expense, string userId);
        Task DeleteAsync(int id, string userId);
        Task<bool>HasExpensesWithTagAsync(int tagId);
    }
}
