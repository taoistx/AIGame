namespace AIGame.AiService.Pipeline;

public class AiException : InvalidOperationException
{
    public AiException(string message) : base(message) { }
    public AiException(string message, Exception inner) : base(message, inner) { }
}

public class AiAuthenticationException : AiException
{
    public AiAuthenticationException(string message) : base(message) { }
}

public class AiRateLimitException : AiException
{
    public TimeSpan? RetryAfter { get; }
    public AiRateLimitException(string message, TimeSpan? retryAfter = null) : base(message)
    {
        RetryAfter = retryAfter;
    }
}

public class AiTimeoutException : AiException
{
    public AiTimeoutException(string message) : base(message) { }
}

public class AiServerException : AiException
{
    public int StatusCode { get; }
    public AiServerException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class AiInvalidRequestException : AiException
{
    public AiInvalidRequestException(string message) : base(message) { }
}
