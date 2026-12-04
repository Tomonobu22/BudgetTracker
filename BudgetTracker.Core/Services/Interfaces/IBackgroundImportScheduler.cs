using System;
using System.Collections.Generic;
using System.Text;

namespace BudgetTracker.Core.Services.Interfaces
{
    public interface IBackgroundImportScheduler
    {
        Task EnqueueImportAsync(int importId);
    }
}
