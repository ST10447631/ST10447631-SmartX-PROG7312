using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveAsync(string deviceMac, IFormFile file, CancellationToken ct = default);
    string GetFilePath(string deviceMac, string fileName);
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//