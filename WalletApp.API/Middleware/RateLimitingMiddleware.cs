using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using System.Net;

namespace WalletApp.API.Middleware;

// Middleware to enforce rate limiting based on client IP addresses using the Token Bucket algorithm.
public class RateLimitingMiddleware
{
    // Dependencies injected via constructor
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitingMiddleware> _logger;

    private readonly int _maxTokens = 60;
    private readonly TimeSpan _refillInterval = TimeSpan.FromSeconds(1);
    private readonly int _tokensPerRefill = 1;

    public RateLimitingMiddleware(
        RequestDelegate next,
        IMemoryCache cache,
        ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
    }

    // Main middleware invocation method
    public async Task InvokeAsync(HttpContext context)
    {
        // Extract client IP address
        var clientIp = GetClientIpAddress(context);

        // Check if the request is allowed based on rate limiting
        if (!await IsRequestAllowedAsync(clientIp))
        {
            // Rate limit exceeded response
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.ContentType = "application/json";

            // Suggest retry after 60 seconds
            context.Response.Headers["Retry-After"] = "60";

            // Return JSON response with error details
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Rate limit exceeded",
                message = $"Too many requests from {clientIp}. Maximum {_maxTokens} requests per minute allowed.",
                statusCode = 429,
                retryAfter = "60 seconds"
            });

            _logger.LogWarning("Rate limit exceeded for IP: {IpAddress}", clientIp);
            return;
        }

        await _next(context);
    }

    // Check if the request is allowed based on the Token Bucket algorithm
    private async Task<bool> IsRequestAllowedAsync(string clientIp)
    {
        var cacheKey = $"ratelimit_{clientIp}";

        if (!_cache.TryGetValue<TokenBucket>(cacheKey, out var bucket))
        {
            bucket = new TokenBucket
            {
                Tokens = _maxTokens,
                LastRefillTime = DateTime.UtcNow
            };

            _cache.Set(
                cacheKey,
                bucket,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
                    Size = 1
                });

            bucket.Tokens--;
            return true;
        }

        // Refill tokens based on elapsed time
        var now = DateTime.UtcNow;
        var timeSinceLastRefill = now - bucket.LastRefillTime;
        var refillIntervalsElapsed = (int)(timeSinceLastRefill.TotalSeconds / _refillInterval.TotalSeconds);

        if (refillIntervalsElapsed > 0)
        {
            var tokensToAdd = refillIntervalsElapsed * _tokensPerRefill;
            bucket.Tokens = Math.Min(bucket.Tokens + tokensToAdd, _maxTokens);
            bucket.LastRefillTime = now;
        }

        // Check if there are tokens available
        if (bucket.Tokens > 0)
        {
            bucket.Tokens--;

            _cache.Set(
                cacheKey,
                bucket,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
                    Size = 1
                });

            return true;
        }
        else
        {
            _cache.Set(
                cacheKey,
                bucket,
                new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
                    Size = 1
                });

            return false;
        }
    }

    // Extract the client's IP address from the HTTP context
    private string GetClientIpAddress(HttpContext context)
    {
        // Check for X-Forwarded-For header first (in case of proxies)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {

            var ips = forwardedFor.Split(',');
            if (ips.Length > 0)
            {
                return ips[0].Trim();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    // Token Bucket class to track tokens and last refill time
    private class TokenBucket
    {
        public int Tokens { get; set; }
        public DateTime LastRefillTime { get; set; }
    }
}

// Extension method to add the RateLimitingMiddleware to the application pipeline
public static class RateLimitingMiddlewareExtensions
{
    public static IApplicationBuilder UseRateLimiting(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RateLimitingMiddleware>();
    }
}