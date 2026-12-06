namespace PadNav.Core.Telemetry;

/// <summary>Fixed-size ring buffer of recent values for the sparkline charts.</summary>
public sealed class History
{
    private readonly double[] _buffer;
    private int _count, _start;

    public History(int capacity) => _buffer = new double[capacity];

    public int Count => _count;

    public void Add(double value)
    {
        if (_count < _buffer.Length)
        {
            _buffer[(_start + _count++) % _buffer.Length] = value;
            return;
        }

        _buffer[_start] = value;
        _start = (_start + 1) % _buffer.Length;
    }

    /// <summary>Oldest first.</summary>
    public double[] ToArray()
    {
        var result = new double[_count];
        for (int i = 0; i < _count; i++)
        {
            result[i] = _buffer[(_start + i) % _buffer.Length];
        }

        return result;
    }
}
