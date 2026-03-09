#nullable enable

static class AppConstants
{
    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 20;
    public const int MaxBulkUsers = 100;
    public const int SearchResultLimit = 50;
    public const int MaxNameLength = 100;
    public const int MaxRequestBodySize = 10_485_760; // 10MB
    public const int RateLimitPerMinute = 100;
    public const int DatabaseRetryCount = 3;
    public const int DatabaseTimeoutSeconds = 30;
    public const long MemoryThresholdBytes = 500_000_000;
    public const int CacheExpirationMinutes = 5;
    public const int UsersCacheExpirationSeconds = 30;
}
