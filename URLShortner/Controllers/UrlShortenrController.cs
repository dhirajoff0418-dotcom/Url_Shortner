using Microsoft.AspNetCore.Mvc;
using URLShortner.Services;

namespace URLShortner.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UrlShortenrController : ControllerBase
    {
        private readonly IUrlService _urlService;

        public UrlShortenrController(IUrlService urlService)
        {
            _urlService = urlService;
        }

        [HttpPost("url/short")]
        public async Task<IActionResult> ShortUrl([FromBody] ShortUrlRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Url))
                return BadRequest("URL is required.");

            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return BadRequest("Invalid URL.");

            var result = await _urlService.ShortenUrlAsync(request.Url);

            string shortUrl = $"{Request.Scheme}://{Request.Host}/api/UrlShortenr/{result.ShortCode}";

            return Ok(new
            {
                result.OriginalUrl,
                result.ShortCode,
                ShortUrl = shortUrl
            });
        }

        [HttpGet("{code}")]
        public async Task<IActionResult> RedirectToOriginal(string code)
        {
            var originalUrl = await _urlService.GetOriginalUrlAsync(code);

            if (originalUrl is null)
                return NotFound("Short URL not found.");

            return Redirect(originalUrl);
        }
    }

    public record ShortUrlRequest(string Url);
}
