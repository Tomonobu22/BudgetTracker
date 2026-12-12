using AutoMapper;
using BudgetTracker.Core.DTOs;
using BudgetTracker.Core.Enums;
using BudgetTracker.Core.Models;
using BudgetTracker.Core.Services.Interfaces;
using BudgetTracker.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens.Experimental;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BudgetTracker.Controllers
{
    [Authorize]
    public class ExpenseController : Controller
    {
        private readonly IExpenseAppService _expenseAppService;
        private readonly ITagAppService _tagAppService;
        private readonly IMapper _mapper;

        public ExpenseController(IExpenseAppService expenseAppService, ITagAppService tagAppService, IMapper mapper)
        {
            _expenseAppService = expenseAppService;
            _tagAppService = tagAppService;
            _mapper = mapper;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // GET: Expense
        public async Task<IActionResult> Index(int page = 1)
        {
            // For add new
            var tags = _tagAppService.GetAllTagsAsync(RecordType.Expense, CurrentUserId);
            ViewBag.Tags = new SelectList(tags.Result, "Id", "Name");

            var expenses = await _expenseAppService.GetPagedByUserAsync(CurrentUserId, new PagingRequestDto { PageNumber = page, PageSize = 10 });
            var categories = tags.Result.Select(t => t.Name).Distinct().ToList();
            ViewBag.Categories = categories;
            return View(expenses);
        }

        // GET: Filtered Expense
        public async Task<IActionResult> Filter(string? category, string? description, DateTime? startDate, DateTime? endDate, int page = 1)
        {
            var filter = new ExpenseFilterDto
            {
                Category = category,
                Description = description,
                StartDate = startDate,
                EndDate = endDate
            };
            var expenses = await _expenseAppService.GetPagedByUserAsync(CurrentUserId, new PagingRequestDto { PageNumber = page, PageSize = 10 }, filter);
            return PartialView("_ExpenseTablePartial", expenses);
        }

        // POST: Expense/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TagId,Description,Amount,DateIncurred")] ExpenseDto expense, string? newTagName, string[]? additionalDates)
        {
            var dates = SelectedDates.Validate(expense.DateIncurred, nameof(expense.DateIncurred), "date incurred", "expense", additionalDates, ModelState);

            if (!ModelState.IsValid)
            {
                var tags = await _tagAppService.GetAllTagsAsync(RecordType.Expense, CurrentUserId);
                ViewBag.Tags = new SelectList(tags, "Id", "Name");
                ViewBag.Categories = tags.Select(t => t.Name).Distinct().ToList();
                ViewBag.CreateExpense = expense;
                ViewBag.AdditionalDates = additionalDates ?? Array.Empty<string>();
                ViewBag.NewTagName = newTagName;
                ViewBag.OpenCreateModal = true;
                var expenses = await _expenseAppService.GetPagedByUserAsync(CurrentUserId, new PagingRequestDto { PageNumber = 1, PageSize = 10 });
                return View("Index", expenses);
            }

            if (!string.IsNullOrEmpty(newTagName))
            {
                var newTag = new TagDto
                {
                    Name = newTagName,
                    Context = RecordType.Expense
                };
                expense.TagId = await _tagAppService.CreateAsync(newTag, CurrentUserId);
            }

            await _expenseAppService.CreateForDatesAsync(expense, dates, CurrentUserId);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> EditModal(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var expense = await _expenseAppService.GetByIdAsync(id.Value, CurrentUserId);
            if (expense == null)
            {
                return NotFound();
            }

            var tags = _tagAppService.GetAllTagsAsync(RecordType.Expense, CurrentUserId);
            ViewBag.Tags = new SelectList(tags.Result, "Id", "Name");
            return PartialView("_EditModal", expense);
        }

        // POST: Expense/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,TagId,Description,Amount,DateIncurred")] ExpenseDto dto, string? newTagName)
        {
            if (id != dto.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var tags = await _tagAppService.GetAllTagsAsync(RecordType.Expense, CurrentUserId);
                ViewBag.Tags = new SelectList(tags, "Id", "Name");
                ViewBag.NewTagName = newTagName;
                return PartialView("_EditModal", dto);
            }

            if (!string.IsNullOrEmpty(newTagName))
            {
                var newTag = new TagDto
                {
                    Name = newTagName,
                    Context = RecordType.Expense
                };
                dto.TagId = await _tagAppService.CreateAsync(newTag, CurrentUserId);
            }

            await _expenseAppService.UpdateAsync(dto, CurrentUserId);
            return Json(new { success = true });
        }

        // GET: Expense/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var expense = await _expenseAppService.GetByIdAsync(id.Value, CurrentUserId);      
            if (expense == null)
            {
                return NotFound();
            }

            return View(expense);
        }

        // POST: Expense/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _expenseAppService.DeleteAsync(id, CurrentUserId);
            return RedirectToAction(nameof(Index));
        }
        
        private bool ExpenseExists(int id)
        {
            return _expenseAppService.GetByIdAsync(id, CurrentUserId).Result != null;
        }
    }
}
