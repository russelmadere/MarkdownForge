using MarkdownForge.Core.Exceptions;
using MarkdownForge.Core.Interfaces;

namespace MarkdownForge.Infrastructure.Services
{
    public sealed class HttpImageReader : IImageReader
    {
        private readonly HttpClient _httpClient;

        public bool CanHandle(string path)
        {
            return Uri.TryCreate(path, UriKind.Absolute, out var uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        public byte[] ReadImage(string path)
        {
            try
            {
                var response = _httpClient.GetAsync(path).GetAwaiter().GetResult();
                response.EnsureSuccessStatusCode();
                return response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();

            }
            catch (Exception ex)
            {
                throw new ConversionException($"An error occurred while fetching the image from {path}.", ex);

            }

        }

        public HttpImageReader(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
    }
}
