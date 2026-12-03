using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using URLShortner.Services;

namespace URLShortner.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UrlShortenrController : ControllerBase
    {
        private readonly IUrlService _urlService;
        private readonly ILogger<UrlShortenrController> _logger;

        public UrlShortenrController(IUrlService urlService, ILogger<UrlShortenrController> logger)
        {
            _urlService = urlService;
            _logger = logger;
        }

        [HttpPost("url/short")]
        [EnableRateLimiting("create-url")]
        public async Task<IActionResult> ShortUrl([FromBody] ShortUrlRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Url))
                return BadRequest("URL is required.");

            if (!Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return BadRequest("Invalid URL.");

            var result = await _urlService.ShortenUrlAsync(request.Url);

            _logger.LogInformation("Shortened {OriginalUrl} to {ShortCode}", request.Url, result.ShortCode);

            string shortUrl = $"{Request.Scheme}://{Request.Host}/api/UrlShortenr/{result.ShortCode}";

            return Ok(new
            {
                result.OriginalUrl,
                result.ShortCode,
                ShortUrl = shortUrl
            });
        }

        [HttpGet("{code}")]
        [EnableRateLimiting("redirect-url")]
        public async Task<IActionResult> RedirectToOriginal(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return BadRequest("Code is required.");

            var originalUrl = await _urlService.GetOriginalUrlAsync(code);

            if (originalUrl is null)
            {
                _logger.LogInformation("Short code {Code} not found", code);
                return NotFound("Short URL not found.");
            }

            return Redirect(originalUrl);
        }
    }

    public record ShortUrlRequest(string Url);
}
