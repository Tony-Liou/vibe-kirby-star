namespace KirbyRainbow;

internal sealed class RainbowWake
{
    public const int SamplesPerSecond = 30;
    public const double TravelSpeed = 96; // Unscaled scene pixels per second.
    private const double PeakHold = 0.4;
    private const double ReleaseHalfLife = 0.2;
    private const double JitterSpeed = 8;
    private const double FullWaveSpeed = 180;
    private const double SpeedKnee = 40;
    private static readonly double LogRange = Math.Log(1 + (FullWaveSpeed - JitterSpeed) / SpeedKnee);
    private readonly double[] _strength = new double[8 * SamplesPerSecond];
    private long _latest = -1;
    private double _peak;
    private double _peakTime;

    public void Record(double seconds, double speed)
    {
        long tick = (long)(seconds * SamplesPerSecond);
        for (long i = Math.Max(_latest + 1, tick - _strength.Length + 1); i < tick; i++)
        {
            _strength[i % _strength.Length] = EnvelopeAt((double)i / SamplesPerSecond);
        }

        // Ignore pointer jitter, expand ordinary drag speeds, and cap extreme flicks.
        double excessSpeed = Math.Clamp(speed - JitterSpeed, 0, FullWaveSpeed - JitterSpeed);
        double target = Math.Log(1 + excessSpeed / SpeedKnee) / LogRange;
        double strength = EnvelopeAt(seconds);
        if (target > 0 && target >= strength)
        {
            strength = _peak = target;
            _peakTime = seconds;
        }

        _strength[tick % _strength.Length] = strength;
        _latest = tick;
    }

    private double EnvelopeAt(double seconds)
    {
        // The held packet spans 38.4 pixels, more than half the ripple wavelength (~31).
        double release = Math.Max(0, seconds - _peakTime - PeakHold);
        return _peak * Math.Pow(0.5, release / ReleaseHalfLife);
    }

    public double StrengthAt(double seconds)
    {
        double time = Math.Min(seconds * SamplesPerSecond, _latest);
        if (time < 0 || time <= _latest - _strength.Length + 1)
        {
            return 0;
        }

        long tick = (long)time;
        double a = _strength[tick % _strength.Length];
        double b = _strength[Math.Min(tick + 1, _latest) % _strength.Length];
        double strength = a + (b - a) * (time - tick);
        // Fade the oldest second into the undisturbed, unbounded tail.
        return strength * Math.Min(1, (time - _latest + _strength.Length - 1) / SamplesPerSecond);
    }
}
