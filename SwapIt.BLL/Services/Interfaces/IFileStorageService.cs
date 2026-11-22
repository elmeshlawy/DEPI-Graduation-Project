using SwapIt.BLL.Common;
using SwapIt.BLL.DTOs.Common;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Interfaces
{
    public interface IFileStorageService
    {
        /// <summary>
        /// Validates extension, content-type, file size (&lt;=5MB), and magic byte signatures,
        /// then persists file under {RootPath}/uploads/{folder}/{Guid}{ext}.
        /// </summary>
        /// <param name="file">File data stream and metadata</param>
        /// <param name="folder">Target subfolder: 'listings' or 'avatars'</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>Public relative URL path (e.g. /uploads/listings/{guid}.jpg)</returns>
        Task<Result<string>> SaveAsync(FileUploadDto file, string folder, CancellationToken ct = default);

        /// <summary>
        /// Deletes an uploaded file from disk. Refuses any path attempting directory traversal outside the uploads directory.
        /// </summary>
        /// <param name="relativeUrl">Relative URL of the uploaded file</param>
        /// <returns>Result indicating whether deletion succeeded or path was invalid</returns>
        Result Delete(string? relativeUrl);
    }
}
