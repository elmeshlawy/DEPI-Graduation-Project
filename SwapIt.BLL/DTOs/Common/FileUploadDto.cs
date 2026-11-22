using System.IO;

namespace SwapIt.BLL.DTOs.Common
{
    public class FileUploadDto
    {
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Length { get; set; }
        public Stream Content { get; set; } = Stream.Null;

        public FileUploadDto() { }

        public FileUploadDto(string fileName, string contentType, long length, Stream content)
        {
            FileName = fileName;
            ContentType = contentType;
            Length = length;
            Content = content;
        }
    }
}
