using AutoMapper;
using BudgetTracker.Core.DTOs;
using BudgetTracker.Core.Helpers;
using BudgetTracker.Core.Models;
using BudgetTracker.Core.Repositories.Interfaces;
using BudgetTracker.Core.Services.Implementations;
using BudgetTracker.Core.Services.Interfaces;
using Moq;

namespace BudgetTracker.Core.Tests.Services;

public class ExpenseAppServiceTest
{
    [Fact]
    public async Task CreateForDatesAsync_SavesSeparateExpensesAndInvalidatesEachYear()
    {
        const string userId = "user-1";
        var dto = new ExpenseDto { TagId = 3, Description = "Rent", Amount = 1000 };
        var dates = new[] { new DateTime(2026, 1, 1), new DateTime(2026, 2, 1), new DateTime(2027, 1, 1) };
        var repository = new Mock<IExpenseRepository>();
        var mapper = new Mock<IMapper>();
        var cache = new Mock<ICacheService>();
        mapper.Setup(m => m.Map<Expense>(dto)).Returns(() => new Expense { TagId = dto.TagId, Description = dto.Description, Amount = dto.Amount });
        var service = new ExpenseAppService(repository.Object, mapper.Object, cache.Object);

        await service.CreateForDatesAsync(dto, dates, userId);

        repository.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Expense>>(expenses =>
            expenses.Count() == 3 && expenses.Select(e => e.DateIncurred).SequenceEqual(dates) &&
            expenses.All(e => e.UserId == userId && e.TagId == 3 && e.Description == "Rent" && e.Amount == 1000))), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.GetMonthlySummaryKey(userId, 2026)), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.GetMonthlySummaryKey(userId, 2027)), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.AvailableYearsKey(userId)), Times.Once);
    }

    [Fact]
    public async Task CreateForDatesAsync_SaveFailure_DoesNotInvalidateCache()
    {
        var repository = new Mock<IExpenseRepository>();
        var mapper = new Mock<IMapper>();
        var cache = new Mock<ICacheService>();
        mapper.Setup(m => m.Map<Expense>(It.IsAny<ExpenseDto>())).Returns(new Expense());
        repository.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Expense>>())).ThrowsAsync(new InvalidOperationException("Save failed"));
        var service = new ExpenseAppService(repository.Object, mapper.Object, cache.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateForDatesAsync(new ExpenseDto(), new[] { new DateTime(2026, 1, 1) }, "user-1"));

        cache.Verify(c => c.Remove(It.IsAny<string>()), Times.Never);
    }
}
