using System.Security.Claims;
using AutoMapper;
using BudgetTracker.Controllers;
using BudgetTracker.Core.DTOs;
using BudgetTracker.Core.Enums;
using BudgetTracker.Core.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace BudgetTracker.Web.Tests.Controllers;

public class ExpenseControllerTests
{
    private const string UserId = "user-1";
    private readonly Mock<IExpenseAppService> _expenses = new();
    private readonly Mock<ITagAppService> _tags = new();
    private readonly ExpenseController _controller;

    public ExpenseControllerTests()
    {
        _controller = new ExpenseController(_expenses.Object, _tags.Object, Mock.Of<IMapper>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }))
                }
            }
        };
        _tags.Setup(t => t.GetAllTagsAsync(RecordType.Expense, UserId)).ReturnsAsync(Array.Empty<TagDto>());
        _expenses.Setup(e => e.GetPagedByUserAsync(UserId, It.IsAny<PagingRequestDto>(), null))
            .ReturnsAsync(new PagedResultDto<ExpenseDto>());
    }

    [Fact]
    public async Task Create_MultipleDates_CreatesOneBatchAndOneCategory()
    {
        var expense = new ExpenseDto { Description = "Rent", Amount = 1000, DateIncurred = new DateTime(2026, 1, 1) };
        var additionalDates = Enumerable.Range(2, 11).Select(month => $"2026-{month:D2}-01").ToArray();
        _tags.Setup(t => t.CreateAsync(It.IsAny<TagDto>(), UserId)).ReturnsAsync(42);

        var result = await _controller.Create(expense, "Housing", additionalDates);

        Assert.IsType<RedirectToActionResult>(result);
        _tags.Verify(t => t.CreateAsync(It.Is<TagDto>(tag => tag.Name == "Housing" && tag.Context == RecordType.Expense), UserId), Times.Once);
        _expenses.Verify(e => e.CreateForDatesAsync(It.Is<ExpenseDto>(dto => dto.TagId == 42 && dto.Amount == 1000 && dto.Description == "Rent"),
            It.Is<IEnumerable<DateTime>>(dates => dates.SequenceEqual(Enumerable.Range(1, 12).Select(month => new DateTime(2026, month, 1)))), UserId), Times.Once);
    }

    [Fact]
    public async Task Create_SingleDate_CreatesOneExpense()
    {
        var date = new DateTime(2026, 3, 5);
        var expense = new ExpenseDto { DateIncurred = date, TagId = 7 };

        await _controller.Create(expense, null, null);

        _expenses.Verify(e => e.CreateForDatesAsync(expense, It.Is<IEnumerable<DateTime>>(dates => dates.SequenceEqual(new[] { date })), UserId), Times.Once);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("2026-01-01")]
    [InlineData("not-a-date")]
    [InlineData("")]
    public async Task Create_InvalidOrDuplicateDate_RedisplaysFormWithoutCreatingAnything(string additionalDate)
    {
        var expense = new ExpenseDto { Description = "Rent", DateIncurred = new DateTime(2026, 1, 1) };

        var result = await _controller.Create(expense, "Housing", new[] { additionalDate });

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Index", view.ViewName);
        Assert.False(_controller.ModelState.IsValid);
        Assert.Same(expense, _controller.ViewBag.CreateExpense);
        Assert.Equal(new[] { additionalDate }, (string[])_controller.ViewBag.AdditionalDates);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
        _expenses.Verify(e => e.CreateForDatesAsync(It.IsAny<ExpenseDto>(), It.IsAny<IEnumerable<DateTime>>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Create_MissingPrimaryDate_DoesNotSave()
    {
        var result = await _controller.Create(new ExpenseDto(), null, Array.Empty<string>());

        Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        _expenses.Verify(e => e.CreateForDatesAsync(It.IsAny<ExpenseDto>(), It.IsAny<IEnumerable<DateTime>>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Edit_InvalidModel_ReturnsEditPartialWithTagsWithoutSaving()
    {
        var expense = new ExpenseDto { Id = 12 };
        _controller.ModelState.AddModelError("Amount", "Amount is required.");

        var result = await _controller.Edit(12, expense, "New category");

        var partial = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("_EditModal", partial.ViewName);
        Assert.IsType<Microsoft.AspNetCore.Mvc.Rendering.SelectList>(_controller.ViewBag.Tags);
        Assert.Equal("New category", (string)_controller.ViewBag.NewTagName);
        _tags.Verify(t => t.CreateAsync(It.IsAny<TagDto>(), It.IsAny<string>()), Times.Never);
        _expenses.Verify(e => e.UpdateAsync(It.IsAny<ExpenseDto>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Edit_ValidModel_UpdatesAndReturnsSuccessJson()
    {
        var expense = new ExpenseDto { Id = 12, Description = "Rent", Amount = 1000, DateIncurred = new DateTime(2026, 1, 1) };
        _expenses.Setup(e => e.UpdateAsync(expense, UserId)).Returns(Task.CompletedTask);

        var result = await _controller.Edit(12, expense, null);

        var json = Assert.IsType<JsonResult>(result);
        Assert.Equal(true, json.Value!.GetType().GetProperty("success")!.GetValue(json.Value));
        _expenses.Verify(e => e.UpdateAsync(expense, UserId), Times.Once);
    }
}
