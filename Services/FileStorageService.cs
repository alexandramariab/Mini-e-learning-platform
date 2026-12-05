namespace MiniELearning.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

    public class FileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _env;
        private readonly long _maxFileSize = 5 * 1024 * 1024; // Limitǎ de 5 MB
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public FileStorageService(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<string> SaveFileAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return null;

            // 1. Validare dimensiune (dacă e prea mare, aruncă eroare)
            if (file.Length > _maxFileSize)
            {
                throw new InvalidOperationException("The file is too large. The maximum file size is 5 MB.");
            }

            // 2. Validare extensie (.exe sau altele nepermise sunt refuzate)
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("Invalid file type. Only image files (.jpg, .jpeg, .png, .webp) are accepted.");
            }

            // 3. Nume unic pe baza de GUID (numele original nu se folosește pe disc)
            var uniqueFileName = Guid.NewGuid().ToString() + extension;

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return "/uploads/" + uniqueFileName;
        }

        public bool DeleteFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            var relativePath = filePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var physicalPath = Path.Combine(_env.WebRootPath, relativePath);

            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
                return true;
            }

            return false;
        }
    }
