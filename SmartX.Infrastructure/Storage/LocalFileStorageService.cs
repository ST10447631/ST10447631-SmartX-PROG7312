using Microsoft.AspNetCore.Http;
using SmartX.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Infrastructure.Storage
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly string _rootPath;

        public LocalFileStorageService(string? rootPath = null)
        {
            _rootPath = rootPath ?? Path.Combine(AppContext.BaseDirectory, "SensorUploads");
            Directory.CreateDirectory(_rootPath);
        }

        public async Task<string> SaveAsync(string deviceMac, IFormFile file, CancellationToken ct = default)
        {
            string safeMac = deviceMac.Replace(":", "-");
            string deviceFolder = Path.Combine(_rootPath, safeMac);
            Directory.CreateDirectory(deviceFolder);

            string fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{file.FileName}";
            string fullPath = Path.Combine(deviceFolder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream, ct);

            return fileName;
        }

        public string GetFilePath(string deviceMac, string fileName)
        {
            string safeMac = deviceMac.Replace(":", "-");
            return Path.Combine(_rootPath, safeMac, fileName);
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//