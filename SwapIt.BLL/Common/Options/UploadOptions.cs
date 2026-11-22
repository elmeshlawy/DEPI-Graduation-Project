namespace SwapIt.BLL.Common.Options
{
    public class UploadOptions
    {
        public const string SectionName = "Uploads";

        /// <summary>
        /// Absolute physical root directory where uploads are stored on disk.
        /// NOTE: The Presentation Layer (PL) must set this from IWebHostEnvironment.WebRootPath in Program.cs (done in Phase 5).
        /// When left empty/unconfigured, falls back to Path.Combine(Directory.GetCurrentDirectory(), "wwwroot").
        /// </summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// Public URL request path prefix (e.g. "" or "/uploads")
        /// </summary>
        public string RequestPath { get; set; } = string.Empty;
    }
}
