using System;

namespace SwapIt.Tests.Fakes
{
    public class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public FakeTimeProvider(DateTimeOffset? initialTime = null)
        {
            _utcNow = initialTime ?? new DateTimeOffset(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void SetUtcNow(DateTimeOffset newTime) => _utcNow = newTime;

        public void Advance(TimeSpan duration) => _utcNow = _utcNow.Add(duration);
    }
}
