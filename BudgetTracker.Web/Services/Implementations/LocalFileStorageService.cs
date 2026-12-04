using BudgetTracker.Core.Services.Interfaces;

namespace BudgetTracker.Web.Services.Implementations
{
    public class LocalFileStorageService: IFileStorageService
    {
        private readonly string _storagePath;

        public LocalFileStorageService(string storagePath)
        {
            _storagePath = storagePath;
            Directory.CreateDirectory(_storagePath);
        }

        public Task DeleteAsync(string filePath)
        {
            // Use Path.GetFileName to prevent directory traversal attacks and ensure that the file is deleted only from the designated storage path.
            // If filePath is C:\some\path\file.txt, Path.GetFileName will return file.txt, which is safe to use with the storage path.
            var safeFileName = Path.GetFileName(filePath);
            var fullPath = Path.Combine(_storagePath, safeFileName);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return Task.CompletedTask;
        }

        public Task<Stream> DownloadAsync(string filePath)
        {
            // Use Path.GetFileName to prevent directory traversal attacks and ensure that the file is accessed only from the designated storage path.
            // If filePath is C:\some\path\file.txt, Path.GetFileName will return file.txt, which is safe to use with the storage path.
            var safeFileName = Path.GetFileName(filePath);
            var fullPath = Path.Combine(_storagePath, safeFileName);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"File not found: {fullPath}");
            }
            return Task.FromResult<Stream>(new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read));
        }

        public async Task<string> UploadAsync(Stream fileStream, string fileName)
        {
            // Use Path.GetFileName to prevent directory traversal attacks and ensure that the file is stored only in the designated storage path.
            // If fileName is C:\some\path\file.txt, Path.GetFileName will return file.txt, which is safe to use with the storage path.
            var storedFileName = $"{Guid.NewGuid()}_{Path.GetFileName(fileName)}";
            var filePath = Path.Combine(_storagePath, storedFileName);
            await using (var fileStreamOutput = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                await fileStream.CopyToAsync(fileStreamOutput);
            }
            return storedFileName;
        }
    }
}
