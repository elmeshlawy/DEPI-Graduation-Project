using Microsoft.AspNetCore.Http;
using SwapIt.BLL.DTOs.Common;
using System.Collections.Generic;

namespace SwapIt.PL.Extensions
{
    public static class FileAdapter
    {
        public static FileUploadDto? ToDto(this IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            return new FileUploadDto(
                file.FileName,
                file.ContentType,
                file.Length,
                file.OpenReadStream());
        }

        public static List<FileUploadDto> ToDtoList(this IEnumerable<IFormFile>? files)
        {
            var list = new List<FileUploadDto>();
            if (files == null)
            {
                return list;
            }

            foreach (var f in files)
            {
                var dto = f.ToDto();
                if (dto != null)
                {
                    list.Add(dto);
                }
            }

            return list;
        }
    }
}
