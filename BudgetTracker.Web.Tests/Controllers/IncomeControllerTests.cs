using System.Security.Claims;
using BudgetTracker.Controllers;
using BudgetTracker.Core.DTOs;
using BudgetTracker.Core.Enums;
using BudgetTracker.Core.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace BudgetTracker.Web.Tests.Controllers;

public class IncomeControllerTests
{
    private const string UserId = "user-1";
    private readonly Mock<IIncomeAppService> _incomes = new();
    private readonly Mock<ITagAppService> _tags = new();
    private readonly IncomeController _controller;

    public IncomeControllerTests()
    {
        _controller = new IncomeController(_incomes.Object, _tags.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }))
                }
            }
        };
        _tags.Setup(t => t.GetAllTagsAsync(RecordType.Income, UserId)).ReturnsAsync(Array.Empty<TagDto>());
        _incomes.Setup(i => i.GetPagedByUserAsync(UserId, It.IsAny<PagingRequestDto>(), null))
            .ReturnsAsync(new PagedResultDto<IncomeDto>());
    }

    [Fact]
    public async Task Create_MultipleDates_CreatesOneBatchAndOneSource()
    {
        var income = new IncomeDto { Description = "Salary", Amount = 1000, DateReceived = new DateTime(2026, 1, 1) };
        var additionalDates = Enumerable.Range(2, 11).Select(month => $"2026-{month:D2}-01").ToArray();
        _tags.Setup(t => t.CreateAsync(It.IsAny<TagDto>(), UserId)).ReturnsAsync(42);

        var result = await _controller.Create(income, "Employer", additionalDates);

        Assert.IsType<RedirectToActionResult>(result);
        _tags.Verify(t => t.CreateAsync(It.Is<TagDto>(tag => tag.Name == "Employer" && tag.Context == RecordType.Income), UserId), Times.Once);
        _incomes.Verify(i => i.CreateForDatesAsync(It.Is<IncomeDto>(dto => dto.TagId == 42 && dto.Amount == 1000 && dto.Description == "Salary"),
            It.Is<IEnumerable<DateTime>>(dates => dates.SequenceEqual(Enumerable.Range(1, 12).Select(month => new DateTime(2026, month, 1)))), UserId), Times.Once);
    }

    [Fact]
    public async Task Create_SingleDate_CreatesOneIncome()
    {
        var date = new DateTime(2026, 3, 5);
        var income = new IncomeDto { DateReceived = date, TagId = 7 };

        await _controller.Create(income, null, null);

        _incomes.Verify(i => i.CreateForDatesAsync(income, It.Is<IEnumerable<DateTime>>(dates => dates.SequenceEqual(new[] { date })), UserId), Times.Once);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("2026-01-01")]
    [InlineData("not-a-date")]
    [InlineData("")]
    public async Task Create_InvalidOrDuplicateDate_RedisplaysFormWithoutCreatingAnything(string additionalDate)
    {
        var income = new IncomeDto { Description = "Salary", DateReceived = new DateTime(2026, 1, 1) };

        var result = await _controller.Create(income, "Employer", new[] { additionalDate });

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Same(income, _controller.ViewBag.CreateIncome);
        Assert.Equal(new[] { additionalDate }, (string[])_controller.ViewBag.AdditionalDates);
        Assert.Equal("Employer", (string)_controller.ViewBag.NewTagName);
        Assert.True((bool)_controller.ViewBag.OpenCreateModal);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
        _incomes.Verify(i => i.CreateForDatesAsync(It.IsAny<IncomeDto>(), It.IsAny<IEnumerable<DateTime>>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_MissingPrimaryDate_DoesNotSave()
    {
        var result = await _controller.Create(new IncomeDto(), null, Array.Empty<string>());

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        _incomes.Verify(i => i.CreateForDatesAsync(It.IsAny<IncomeDto>(), It.IsAny<IEnumerable<DateTime>>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_OtherValidationError_PreservesDatesAndDoesNotCreateSource()
    {
        var income = new IncomeDto { DateReceived = new DateTime(2026, 1, 1) };
        _controller.ModelState.AddModelError("Amount", "Invalid amount");

        var result = await _controller.Create(income, "Employer", new[] { "2026-02-01" });

        Assert.IsType<ViewResult>(result);
        Assert.Equal(new[] { "2026-02-01" }, (string[])_controller.ViewBag.AdditionalDates);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
        _incomes.Verify(i => i.CreateForDatesAsync(It.IsAny<IncomeDto>(), It.IsAny<IEnumerable<DateTime>>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Edit_InvalidModel_ReturnsEditPartialWithTagsWithoutSaving()
    {
        var income = new IncomeDto { Id = 12 };
        _controller.ModelState.AddModelError("Description", "Description is required.");

        var result = await _controller.Edit(12, income, "New source");

        var partial = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("_EditModal", partial.ViewName);
        Assert.IsType<Microsoft.AspNetCore.Mvc.Rendering.SelectList>(_controller.ViewBag.Tags);
        Assert.Equal("New source", (string)_controller.ViewBag.NewTagName);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
        _incomes.Verify(i => i.UpdateAsync(It.IsAny<IncomeDto>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Edit_ValidModel_UpdatesAndReturnsSuccessJson()
    {
        var income = new IncomeDto { Id = 12, Description = "Salary", Amount = 1000, DateReceived = new DateTime(2026, 1, 1) };
        _incomes.Setup(i => i.UpdateAsync(income, UserId)).Returns(Task.CompletedTask);

        var result = await _controller.Edit(12, income, null);

        var json = Assert.IsType<JsonResult>(result);
        Assert.Equal(true, json.Value!.GetType().GetProperty("success")!.GetValue(json.Value));
        _incomes.Verify(i => i.UpdateAsync(income, UserId), Times.Once);
    }
}
