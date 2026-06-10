using AIGame.AiService.Configuration;

namespace AIGame.AiService.Pipeline;

public class RetryHandler
{
    private readonly RetryConfig _config;

    private static readonly int[] RetryableStatusCodes = [429, 500, 502, 503, 504];

    public RetryHandler(RetryConfig config)
    {
        _config = config;
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct = default)
    {
        int attempt = 0;
        while (true)
        {
            try
            {
                ct.ThrowIfCancellationRequested();
                return await operation(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                // The operation itself timed out, not our token
                throw new AiTimeoutException("AI request timed out.");
            }
            catch (AiAuthenticationException) { throw; }
            catch (AiInvalidRequestException) { throw; }
            catch (AiException ex) when (IsRetryable(ex))
            {
                attempt++;
                if (attempt > _config.MaxRetries)
                    throw;

                var delay = CalculateDelay(attempt);
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                attempt++;
                if (attempt > _config.MaxRetries)
                    throw new AiException("AI request failed after retries.", ex);

                var delay = CalculateDelay(attempt);
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                attempt++;
                if (attempt > _config.MaxRetries)
                    throw new AiTimeoutException("AI request timed out after retries.");

                var delay = CalculateDelay(attempt);
                await Task.Delay(delay, ct).ConfigureAwait(false);
            }
        }
    }

    private bool IsRetryable(AiException ex)
    {
        return ex is AiRateLimitException or AiServerException;
    }

    private int CalculateDelay(int attempt)
    {
        // Exponential backoff with jitter: baseDelay * 2^(attempt-1) * (0.5 + random*0.5)
        var exponential = _config.BaseDelayMs * Math.Pow(2, attempt - 1);
        var clamped = Math.Min(exponential, _config.MaxDelayMs);
        var jitter = 0.5 + Random.Shared.NextDouble() * 0.5;
        return (int)(clamped * jitter);
    }
}
