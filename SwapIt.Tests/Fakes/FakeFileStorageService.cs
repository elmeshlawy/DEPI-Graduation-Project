using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Common;
using SwapIt.BLL.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.Tests.Fakes
{
    public class FakeFileStorageService : IFileStorageService
    {
        public List<string> SavedFiles { get; } = new();
        public List<string> DeletedFiles { get; } = new();

        public Task<Result<string>> SaveAsync(FileUploadDto file, string folder, CancellationToken ct = default)
        {
            var path = $"/uploads/{folder}/{Guid.NewGuid()}.jpg";
            SavedFiles.Add(path);
            return Task.FromResult(Result.Ok(path));
        }

        public Result Delete(string? relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl))
                return Result.Ok();

            DeletedFiles.Add(relativeUrl);
            return Result.Ok();
        }
    }
}
