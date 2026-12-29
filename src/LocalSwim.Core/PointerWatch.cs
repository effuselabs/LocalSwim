namespace LocalSwim.Core;

/// <summary>
/// Decides whether pointer movements or unreadable pointer checks mean the person wants to stop.
/// Safe to call from both the message thread and the input thread.
/// </summary>
public sealed class PointerWatch
{
    public const int NormalLimit = 15, SettleLimit = 60, SettleMs = 1000, MaxFailedReads = 5;

    private readonly Func<long> _clock;
    private readonly Lock _gate = new();
    private int _anchorX, _anchorY, _lastX, _lastY;
    private long _settledAt;
    private bool _asking, _reanchor, _wasAway;
    private int _failedReads;

    public PointerWatch(int x, int y, Func<long>? clockMs = null)
    {
        _clock = clockMs ?? (() => Environment.TickCount64);
        (_anchorX, _anchorY, _lastX, _lastY) = (x, y, x, y);
        _settledAt = _clock() + SettleMs;
        _reanchor = true;
    }

    public bool IsAsking { get { lock (_gate) return _asking; } }

    /// <summary>While a question is open, moving the pointer does not stop. Once answered, allow small hand drift for a second.</summary>
    public void Asking(bool asking, (int X, int Y)? pointer = null)
    {
        lock (_gate)
        {
            if (pointer is var (px, py)) (_lastX, _lastY) = (px, py);
            _failedReads = 0;
            _wasAway = false;
            if (asking)
            {
                _asking = true;
                (_anchorX, _anchorY) = (_lastX, _lastY);
                _reanchor = false;
            }
            else
            {
                _asking = false;
                (_anchorX, _anchorY) = (_lastX, _lastY);
                _settledAt = _clock() + SettleMs;
                _reanchor = true;
            }
        }
    }

    /// <summary>Reports a pointer movement event. LocalSwim's own tagged moves shift the anchor without stopping.</summary>
    public bool Moved(int x, int y, bool tagged = false)
    {
        lock (_gate)
        {
            _failedReads = 0;
            if (tagged || _asking)
            {
                (_anchorX, _anchorY, _lastX, _lastY) = (x, y, x, y);
                _wasAway = false;
                return false;
            }
            var limit = CurrentLimit();
            (_lastX, _lastY) = (x, y);
            return IsAway(x, y, limit);
        }
    }

    /// <summary>Periodic pointer check for tools that move the pointer without mouse events. Must be away twice in a row.</summary>
    public bool Looked(int x, int y)
    {
        lock (_gate)
        {
            _failedReads = 0;
            if (_asking)
            {
                (_anchorX, _anchorY, _lastX, _lastY) = (x, y, x, y);
                _wasAway = false;
                return false;
            }
            var limit = CurrentLimit();
            var away = IsAway(x, y, limit);
            if (!away) (_lastX, _lastY) = (x, y);
            var stop = away && _wasAway;
            _wasAway = away;
            return stop;
        }
    }

    /// <summary>Called when the system cannot report the pointer position, such as on a locked screen.</summary>
    public bool LookFailed()
    {
        lock (_gate)
        {
            if (_asking)
            {
                _failedReads = 0;
                return false;
            }
            return ++_failedReads >= MaxFailedReads;
        }
    }

    private int CurrentLimit()
    {
        if (_clock() < _settledAt) return SettleLimit;
        if (_reanchor)
        {
            (_anchorX, _anchorY) = (_lastX, _lastY);
            _reanchor = false;
            _wasAway = false;
        }
        return NormalLimit;
    }

    private bool IsAway(int x, int y, int limit) =>
        Math.Abs(x - _anchorX) > limit || Math.Abs(y - _anchorY) > limit;
}
