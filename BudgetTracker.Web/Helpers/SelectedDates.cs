using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BudgetTracker.Web.Helpers;

public static class SelectedDates
{
    public static List<DateTime> Validate(DateTime primaryDate, string primaryField, string dateLabel,
        string recordName, IEnumerable<string>? additionalDates, ModelStateDictionary modelState)
    {
        var dates = new List<DateTime>();
        if (primaryDate == default)
        {
            modelState.AddModelError(primaryField, $"Select a valid {dateLabel}.");
        }
        else
        {
            dates.Add(primaryDate.Date);
        }

        foreach (var value in additionalDates ?? Array.Empty<string>())
        {
            if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date == default)
            {
                modelState.AddModelError("additionalDates", $"Enter a valid date for every additional {recordName} date.");
            }
            else
            {
                dates.Add(date);
            }
        }

        if (dates.Distinct().Count() != dates.Count)
        {
            modelState.AddModelError("additionalDates", $"Each {recordName} date must be unique.");
        }

        return dates;
    }
}
