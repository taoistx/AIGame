using AIGame.AiService.Configuration;

namespace AIGame.AiService.Pipeline;

/// <summary>
/// Token-bucket rate limiter.
/// Allows burst up to the configured per-minute limit, then refills smoothly.
/// </summary>
public class RateLimiter : IDisposable
{
    private readonly int _maxTokens;
    private readonly double _refillRatePerMs;
    private double _tokens;
    private DateTime _lastRefill;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private bool _disposed;

    public RateLimiter(RateLimitConfig? config)
    {
        if (config == null)
        {
            _maxTokens = int.MaxValue;
            _tokens = int.MaxValue;
            _refillRatePerMs = 0;
            return;
        }

        _maxTokens = config.MaxRequestsPerMinute;
        _tokens = _maxTokens;
        _refillRatePerMs = _maxTokens / 60_000.0;
        _lastRefill = DateTime.UtcNow;
    }

    public async Task WaitAsync(CancellationToken ct = default)
    {
        if (_maxTokens == int.MaxValue)
            return;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            await _semaphore.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                RefillTokens();

                if (_tokens >= 1.0)
                {
                    _tokens -= 1.0;
                    return;
                }

                // Calculate how long until we have at least 1 token
                var deficit = 1.0 - _tokens;
                var waitMs = (int)(deficit / _refillRatePerMs) + 1;
            }
            finally
            {
                _semaphore.Release();
            }

            // Wait outside the lock
            await Task.Delay(100, ct).ConfigureAwait(false);
        }
    }

    private void RefillTokens()
    {
        var now = DateTime.UtcNow;
        var elapsed = (now - _lastRefill).TotalMilliseconds;
        if (elapsed > 0)
        {
            _tokens = Math.Min(_maxTokens, _tokens + elapsed * _refillRatePerMs);
            _lastRefill = now;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _semaphore.Dispose();
            _disposed = true;
        }
    }
}
