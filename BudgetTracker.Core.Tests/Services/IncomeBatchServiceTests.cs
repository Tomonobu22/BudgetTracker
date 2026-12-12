using AutoMapper;
using BudgetTracker.Core.DTOs;
using BudgetTracker.Core.Helpers;
using BudgetTracker.Core.Models;
using BudgetTracker.Core.Repositories.Interfaces;
using BudgetTracker.Core.Services.Implementations;
using BudgetTracker.Core.Services.Interfaces;
using Moq;

namespace BudgetTracker.Core.Tests.Services;

public class IncomeBatchServiceTests
{
    [Fact]
    public async Task CreateForDatesAsync_SavesSeparateIncomesAndInvalidatesEachYear()
    {
        const string userId = "user-1";
        var dto = new IncomeDto { TagId = 3, Description = "Salary", Amount = 1000 };
        var dates = new[] { new DateTime(2026, 1, 1), new DateTime(2026, 2, 1), new DateTime(2027, 1, 1) };
        var repository = new Mock<IIncomeRepository>();
        var mapper = new Mock<IMapper>();
        var cache = new Mock<ICacheService>();
        mapper.Setup(m => m.Map<Income>(dto)).Returns(() => new Income { TagId = dto.TagId, Description = dto.Description, Amount = dto.Amount });
        var service = new IncomeAppService(repository.Object, mapper.Object, cache.Object);

        await service.CreateForDatesAsync(dto, dates, userId);

        repository.Verify(r => r.AddRangeAsync(It.Is<IEnumerable<Income>>(incomes =>
            incomes.Count() == 3 && incomes.Select(i => i.DateReceived).SequenceEqual(dates) &&
            incomes.All(i => i.UserId == userId && i.TagId == 3 && i.Description == "Salary" && i.Amount == 1000))), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.GetMonthlySummaryKey(userId, 2026)), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.GetMonthlySummaryKey(userId, 2027)), Times.Once);
        cache.Verify(c => c.Remove(CacheKeys.AvailableYearsKey(userId)), Times.Once);
    }

    [Fact]
    public async Task CreateForDatesAsync_SaveFailure_DoesNotInvalidateCache()
    {
        var repository = new Mock<IIncomeRepository>();
        var mapper = new Mock<IMapper>();
        var cache = new Mock<ICacheService>();
        mapper.Setup(m => m.Map<Income>(It.IsAny<IncomeDto>())).Returns(new Income());
        repository.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Income>>())).ThrowsAsync(new InvalidOperationException("Save failed"));
        var service = new IncomeAppService(repository.Object, mapper.Object, cache.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateForDatesAsync(new IncomeDto(), new[] { new DateTime(2026, 1, 1) }, "user-1"));

        cache.Verify(c => c.Remove(It.IsAny<string>()), Times.Never);
    }
}
