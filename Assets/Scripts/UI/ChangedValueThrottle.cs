using System.Collections.Generic;
namespace TradeSim.UI
{
    // The caller supplies the current value each frame: intermediate changes are coalesced.
    public sealed class ChangedValueThrottle<T>
    {
        bool _hasValue;
        T _last;
        double _nextTime;
        public bool TryTake(T value, double now)
        {
            if (_hasValue && (EqualityComparer<T>.Default.Equals(_last, value) || now < _nextTime)) return false;
            _hasValue = true; _last = value; _nextTime = now + 1;
            return true;
        }
        public void Reset() { _hasValue = false; _last = default; _nextTime = 0; }
    }
}
