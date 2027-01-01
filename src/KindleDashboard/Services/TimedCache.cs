namespace KindleDashboard.Services;

internal sealed class TimedCache<T>
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private T? _value;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;
    private bool _hasValue;

    public async Task<T> GetAsync(TimeSpan ttl, Func<CancellationToken, Task<T>> factory, CancellationToken cancellationToken)
    {
        if (_hasValue && DateTimeOffset.UtcNow < _expiresAt)
        {
            return _value!;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_hasValue && DateTimeOffset.UtcNow < _expiresAt)
            {
                return _value!;
            }

            var created = await factory(cancellationToken).ConfigureAwait(false);
            _value = created;
            _hasValue = true;
            _expiresAt = ttl <= TimeSpan.Zero ? DateTimeOffset.MinValue : DateTimeOffset.UtcNow.Add(ttl);
            return created;
        }
        finally
        {
            _gate.Release();
        }
    }
}
