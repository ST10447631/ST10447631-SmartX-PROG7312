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
            string deviceFolder = ResolveUnderRoot(safeMac);
            Directory.CreateDirectory(deviceFolder);

            // GetFileName drops any folder part a client puts in the name, so "..\..\x.txt" becomes "x.txt".
            string cleanName = Path.GetFileName(file.FileName);
            if (string.IsNullOrWhiteSpace(cleanName))
                cleanName = "upload";

            string fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss}_{cleanName}";
            string fullPath = ResolveUnderRoot(safeMac, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream, ct);

            return fileName;
        }

        public string GetFilePath(string deviceMac, string fileName)
        {
            string safeMac = deviceMac.Replace(":", "-");
            return ResolveUnderRoot(safeMac, fileName);
        }

        // Builds the full path, then checks it is still inside the storage root.
        // Anything that climbs out of the root (for example with "..") is rejected.
        private string ResolveUnderRoot(params string[] parts)
        {
            string full = Path.GetFullPath(Path.Combine([_rootPath, .. parts]));
            string root = Path.GetFullPath(_rootPath) + Path.DirectorySeparatorChar;

            if (!full.StartsWith(root, StringComparison.Ordinal))
                throw new ArgumentException("Invalid file path.");

            return full;
        }
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//