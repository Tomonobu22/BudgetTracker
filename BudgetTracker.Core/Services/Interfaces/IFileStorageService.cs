using System;
using System.Collections.Generic;
using System.Text;

namespace BudgetTracker.Core.Services.Interfaces
{
    public interface IFileStorageService
    {
        Task<string> UploadAsync(Stream fileStream, string fileName);
        Task<Stream> DownloadAsync(string filePath);
        Task DeleteAsync(string filePath);
    }
}
