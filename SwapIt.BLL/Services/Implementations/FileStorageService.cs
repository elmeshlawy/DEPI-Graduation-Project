using Microsoft.Extensions.Options;
using SwapIt.BLL.Common;
using SwapIt.BLL.Common.Options;
using SwapIt.BLL.DTOs.Common;
using SwapIt.BLL.Services.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SwapIt.BLL.Services.Implementations
{
    public class FileStorageService : IFileStorageService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly string[] AllowedFolders = { "listings", "avatars" };
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png", "image/webp" };

        private readonly UploadOptions _options;

        public FileStorageService(IOptions<UploadOptions> options)
        {
            _options = options.Value;
        }

        public async Task<Result<string>> SaveAsync(FileUploadDto file, string folder, CancellationToken ct = default)
        {
            if (file == null || file.Content == null || file.Length == 0)
                return Result<string>.Fail(ErrorCode.ValidationError, "No file content was provided.");

            if (file.Length > MaxFileSizeBytes)
                return Result<string>.Fail(ErrorCode.ValidationError, $"File size exceeds the 5 MB maximum limit ({file.Length / (1024 * 1024):F1} MB).");

            var normalizedFolder = folder?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!AllowedFolders.Contains(normalizedFolder))
                return Result<string>.Fail(ErrorCode.ValidationError, $"Invalid storage folder '{folder}'. Allowed folders are 'listings' and 'avatars'.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                return Result<string>.Fail(ErrorCode.ValidationError, "Unsupported file format. Only JPG, PNG, and WebP images are allowed.");

            var contentType = file.ContentType.ToLowerInvariant();
            if (!AllowedContentTypes.Contains(contentType))
                return Result<string>.Fail(ErrorCode.ValidationError, "Invalid image MIME content type.");

            // Inspect magic bytes signature
            var signatureResult = await ValidateMagicBytesAsync(file.Content, ext, ct);
            if (!signatureResult.IsSuccess)
                return Result<string>.Fail(ErrorCode.ValidationError, signatureResult.Message);

            // Determine root storage directory
            var rootPath = !string.IsNullOrWhiteSpace(_options.RootPath)
                ? _options.RootPath
                : Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            var uploadsRoot = Path.Combine(rootPath, "uploads", normalizedFolder);
            Directory.CreateDirectory(uploadsRoot);

            var randomFileName = $"{Guid.NewGuid():N}{ext}";
            var destinationFilePath = Path.Combine(uploadsRoot, randomFileName);

            try
            {
                using (var destStream = new FileStream(destinationFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true))
                {
                    if (file.Content.CanSeek)
                        file.Content.Position = 0;

                    await file.Content.CopyToAsync(destStream, ct);
                }

                var requestPrefix = !string.IsNullOrWhiteSpace(_options.RequestPath)
                    ? _options.RequestPath.TrimEnd('/')
                    : "";

                var relativeUrl = $"{requestPrefix}/uploads/{normalizedFolder}/{randomFileName}".Replace('\\', '/');
                return Result<string>.Ok(relativeUrl);
            }
            catch (Exception ex)
            {
                if (File.Exists(destinationFilePath))
                {
                    try { File.Delete(destinationFilePath); } catch { /* ignore cleanup errors */ }
                }

                return Result<string>.Fail(ErrorCode.StorageError, $"Failed to persist uploaded file: {ex.Message}");
            }
        }

        public Result Delete(string? relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl))
                return Result.Ok();

            var cleanUrl = relativeUrl.Trim().Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);

            // Strip request prefix if configured
            if (!string.IsNullOrWhiteSpace(_options.RequestPath))
            {
                var cleanPrefix = _options.RequestPath.Trim('/', '\\');
                if (cleanUrl.StartsWith(cleanPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    cleanUrl = cleanUrl[cleanPrefix.Length..].TrimStart(Path.DirectorySeparatorChar);
                }
            }

            var rootPath = !string.IsNullOrWhiteSpace(_options.RootPath)
                ? _options.RootPath
                : Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            var uploadsDir = Path.GetFullPath(Path.Combine(rootPath, "uploads"));
            var targetFilePath = Path.GetFullPath(Path.Combine(rootPath, cleanUrl));

            // Guard against directory traversal attacks
            if (!targetFilePath.StartsWith(uploadsDir, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail(ErrorCode.SecurityViolation, "Invalid file path. Path traversal outside the uploads directory is prohibited.");
            }

            try
            {
                if (File.Exists(targetFilePath))
                {
                    File.Delete(targetFilePath);
                }

                return Result.Ok();
            }
            catch (Exception ex)
            {
                return Result.Fail(ErrorCode.StorageError, $"Could not delete file: {ex.Message}");
            }
        }

        private static async Task<Result> ValidateMagicBytesAsync(Stream stream, string extension, CancellationToken ct)
        {
            var buffer = new byte[12];
            int read;

            if (stream.CanSeek)
            {
                var originalPosition = stream.Position;
                stream.Position = 0;
                read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
                stream.Position = originalPosition;
            }
            else
            {
                read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
            }

            if (read < 4)
                return Result.Fail(ErrorCode.ValidationError, "The uploaded file is corrupt or empty.");

            // JPEG signature: FF D8 FF
            if (extension is ".jpg" or ".jpeg")
            {
                if (buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF)
                    return Result.Ok();

                return Result.Fail(ErrorCode.ValidationError, "The file header does not match a valid JPEG image.");
            }

            // PNG signature: 89 50 4E 47 0D 0A 1A 0A
            if (extension == ".png")
            {
                if (read >= 8 &&
                    buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47 &&
                    buffer[4] == 0x0D && buffer[5] == 0x0A && buffer[6] == 0x1A && buffer[7] == 0x0A)
                {
                    return Result.Ok();
                }

                return Result.Fail(ErrorCode.ValidationError, "The file header does not match a valid PNG image.");
            }

            // WebP signature: RIFF....WEBP (offset 0: "RIFF", offset 8: "WEBP")
            if (extension == ".webp")
            {
                if (read >= 12 &&
                    buffer[0] == 0x52 && buffer[1] == 0x49 && buffer[2] == 0x46 && buffer[3] == 0x46 &&
                    buffer[8] == 0x57 && buffer[9] == 0x45 && buffer[10] == 0x42 && buffer[11] == 0x50)
                {
                    return Result.Ok();
                }

                return Result.Fail(ErrorCode.ValidationError, "The file header does not match a valid WebP image.");
            }

            return Result.Fail(ErrorCode.ValidationError, "Unsupported file signature.");
        }
    }
}
