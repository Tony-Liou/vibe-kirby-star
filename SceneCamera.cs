using System.Numerics;

namespace KirbyRainbow;

internal sealed class SceneCamera
{
    private const double SampleWindow = 0.1;
    private const double Friction = 5;
    private readonly Queue<(double Start, double End, Vector2 Delta)> _dragSamples = new();
    private Vector2 _glide;
    private double _dragStart;
    private double _lastDragTime;
    private double _glideTime;

    public double Zoom { get; private set; } = 1;
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }

    public double WorldX(double screenX) => (screenX - OffsetX) / Zoom;
    public double WorldY(double screenY) => (screenY - OffsetY) / Zoom;

    public void BeginDrag(double seconds)
    {
        StopMotion();
        _dragStart = _lastDragTime = seconds;
    }

    public double DragBy(int deltaX, int deltaY, double seconds)
    {
        OffsetX += deltaX;
        OffsetY += deltaY;
        if (deltaX != 0 || deltaY != 0)
        {
            _dragSamples.Enqueue((_lastDragTime, seconds, new Vector2(deltaX, deltaY)));
        }
        _lastDragTime = seconds;
        return DragMotion(seconds).Speed;
    }

    public void ReleaseDrag(double seconds)
    {
        _glide = DragMotion(seconds).Velocity;
        _glideTime = seconds;
        _dragSamples.Clear();
    }

    public void StopMotion()
    {
        _glide = Vector2.Zero;
        _dragSamples.Clear();
    }

    public double Advance(double seconds)
    {
        if (_glide == Vector2.Zero)
        {
            return DragMotion(seconds).Speed;
        }

        double decay = Math.Exp(-Friction * (seconds - _glideTime));
        // Integrate velocity over the tick so travel doesn't depend on the refresh rate.
        OffsetX += _glide.X * (1 - decay) / Friction;
        OffsetY += _glide.Y * (1 - decay) / Friction;
        _glide *= (float)decay;
        _glideTime = seconds;
        if (_glide.LengthSquared() < 1)
        {
            _glide = Vector2.Zero;
        }

        return _glide.Length();
    }

    private (Vector2 Velocity, double Speed) DragMotion(double seconds)
    {
        TrimSamples(seconds);
        Vector2 delta = Vector2.Zero;
        double travel = 0;
        foreach (var sample in _dragSamples)
        {
            // A coalesced mouse report can span the start of the velocity window.
            double fraction = sample.Start >= seconds - SampleWindow ? 1
                : (sample.End - (seconds - SampleWindow)) / (sample.End - sample.Start);
            delta += sample.Delta * (float)fraction;
            travel += sample.Delta.Length() * fraction;
        }

        double duration = Math.Clamp(seconds - _dragStart, 1.0 / 60, SampleWindow);
        Vector2 velocity = delta / (float)duration;
        const float maxSpeed = 240;
        if (velocity.LengthSquared() > maxSpeed * maxSpeed)
        {
            velocity = Vector2.Normalize(velocity) * maxSpeed;
        }

        // A quick reversal still excites the rainbow even when net glide velocity is zero.
        return (velocity, Math.Min(travel / duration, maxSpeed));
    }

    private void TrimSamples(double seconds)
    {
        while (_dragSamples.TryPeek(out var sample) && sample.End <= seconds - SampleWindow)
        {
            _dragSamples.Dequeue();
        }
    }

    public void ZoomAt(double factor, double screenX, double screenY)
    {
        StopMotion();
        double newZoom = Math.Clamp(Zoom * factor, 0.5, 4);
        if (newZoom == Zoom)
        {
            return;
        }

        double worldX = WorldX(screenX);
        double worldY = WorldY(screenY);
        OffsetX = screenX - worldX * newZoom;
        OffsetY = screenY - worldY * newZoom;
        Zoom = newZoom;
    }
}
