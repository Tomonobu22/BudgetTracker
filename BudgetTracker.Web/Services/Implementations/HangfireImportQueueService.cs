using BudgetTracker.Core.Services.Interfaces;
using Hangfire;

namespace BudgetTracker.Web.Services.Implementations
{
    // Hangfire is an infrastructure dependency, not business logic. That's why this implementation is in the Web project, not in the Core project.
    public class HangfireImportQueueService: IBackgroundImportScheduler
    {
        private readonly IBackgroundJobClient _backgroundJobClient;

        public HangfireImportQueueService(IBackgroundJobClient backgroundJobClient)
        {
            _backgroundJobClient = backgroundJobClient;
        }

        public Task EnqueueImportAsync(int importId)
        {
            _backgroundJobClient.Enqueue<IImportProcessingService>(service => service.ProcessImportAsync(importId));
            return Task.CompletedTask;
        }

    }
}
