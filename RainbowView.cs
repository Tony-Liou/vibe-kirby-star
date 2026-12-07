using System.Diagnostics;
using System.Drawing;
using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using CellAttribute = Terminal.Gui.Drawing.Attribute;
using Color = Terminal.Gui.Drawing.Color;

namespace KirbyRainbow;

internal sealed class RainbowView : Runnable
{
    private static readonly Rune UpperHalfBlock = new('\u2580');
    private readonly SceneCamera _camera = new();
    private readonly Stopwatch _clock = new();
    private RainbowWake _wake = new();
    private RainbowScene? _scene;
    private Size _sceneSize;
    private object? _animationTimer;
    private IMouse? _mouse;
    private Point? _dragPosition;

    public RainbowView()
    {
        MousePositionTracking = true;
    }

    protected override void OnIsRunningChanged(bool newIsRunning)
    {
        base.OnIsRunningChanged(newIsRunning);

        if (newIsRunning)
        {
            _mouse = App!.Mouse;
            _mouse.UnGrabbedMouse += OnMouseUngrabbed;
            _clock.Restart();
            _animationTimer = App.AddTimeout(TimeSpan.FromSeconds(1.0 / RainbowWake.SamplesPerSecond), () =>
            {
                double seconds = _clock.Elapsed.TotalSeconds;
                _wake.Record(seconds, _camera.Advance(seconds));
                SetNeedsDraw();
                return true;
            });
        }
        else
        {
            StopAnimation();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopAnimation();
        }

        base.Dispose(disposing);
    }

    private void StopAnimation()
    {
        _clock.Stop();
        _camera.StopMotion();
        StopDragging();
        _wake = new RainbowWake();
        _scene = null;
        if (_mouse is not null)
        {
            _mouse.UnGrabbedMouse -= OnMouseUngrabbed;
            _mouse = null;
        }

        if (_animationTimer is not null)
        {
            App?.RemoveTimeout(_animationTimer);
            _animationTimer = null;
        }
    }

    protected override bool OnMouseEvent(Mouse mouse)
    {
        if (_mouse is null)
        {
            return base.OnMouseEvent(mouse);
        }

        if (_dragPosition.HasValue && !_mouse.IsGrabbed(this))
        {
            _camera.StopMotion();
            _dragPosition = null;
        }

        if (mouse.Flags.HasFlag(MouseFlags.LeftButtonReleased))
        {
            if (_dragPosition.HasValue)
            {
                if (mouse.Position is { } releasePosition)
                {
                    MoveDrag(releasePosition);
                }

                _camera.ReleaseDrag(_clock.Elapsed.TotalSeconds);
            }

            StopDragging();
            return true;
        }

        if (mouse.Position is not { } position)
        {
            return base.OnMouseEvent(mouse);
        }

        bool wheelUp = mouse.Flags.HasFlag(MouseFlags.WheeledUp);
        bool wheelDown = mouse.Flags.HasFlag(MouseFlags.WheeledDown);
        if (wheelUp || wheelDown)
        {
            MoveDrag(position);
            _camera.ZoomAt(wheelUp ? 1.25 : 1 / 1.25, position.X, position.Y * 2);
            SetNeedsDraw();
            return true;
        }

        if (mouse.Flags.HasFlag(MouseFlags.LeftButtonPressed))
        {
            if (_dragPosition.HasValue)
            {
                MoveDrag(position);
            }
            else if (!mouse.Flags.HasFlag(MouseFlags.PositionReport))
            {
                _mouse.GrabMouse(this);
                if (_mouse.IsGrabbed(this))
                {
                    _camera.BeginDrag(_clock.Elapsed.TotalSeconds);
                    _dragPosition = position;
                }
            }

            return true;
        }

        if (mouse.Flags.HasFlag(MouseFlags.PositionReport) && _dragPosition.HasValue)
        {
            // A button-up motion report also recovers a release lost outside the terminal.
            _camera.StopMotion();
            StopDragging();
            return true;
        }

        return base.OnMouseEvent(mouse);
    }

    private void MoveDrag(Point position)
    {
        if (_dragPosition is not { } previous)
        {
            return;
        }

        double seconds = _clock.Elapsed.TotalSeconds;
        double speed = _camera.DragBy(position.X - previous.X, (position.Y - previous.Y) * 2, seconds);
        _wake.Record(seconds, speed);
        _dragPosition = position;
        SetNeedsDraw();
    }

    private void StopDragging()
    {
        _dragPosition = null;
        if (_mouse?.IsGrabbed(this) == true)
        {
            _mouse.UngrabMouse();
        }
    }

    private void OnMouseUngrabbed(object? sender, ViewEventArgs e)
    {
        if (e.View == this && _dragPosition.HasValue)
        {
            _camera.StopMotion();
            _dragPosition = null;
        }
    }

    protected override bool OnKeyDown(Key key)
    {
        if (key == Key.Esc || key == Key.Q || key == Key.Q.WithShift || key == Key.C.WithCtrl)
        {
            RequestStop();
            return true;
        }

        return base.OnKeyDown(key);
    }

    protected override bool OnDrawingContent(DrawContext? context)
    {
        int width = Viewport.Width;
        int height = Viewport.Height;
        if (width <= 0 || height <= 0)
        {
            return true;
        }

        Size sceneSize = new(width, height * 2);
        if (_scene is null || _sceneSize != sceneSize)
        {
            _scene = new RainbowScene(sceneSize.Width, sceneSize.Height, _wake);
            _sceneSize = sceneSize;
        }

        _scene.Render(_clock.Elapsed.TotalSeconds);

        for (int row = 0; row < height; row++)
        {
            double upperY = _camera.WorldY(row * 2);
            double lowerY = _camera.WorldY(row * 2 + 1);
            for (int column = 0; column < width; column++)
            {
                // One terminal cell contains two square-ish, independently colored pixels.
                double worldX = _camera.WorldX(column);
                Color upper = _scene.Sample(worldX, upperY);
                Color lower = _scene.Sample(worldX, lowerY);
                SetAttribute(new CellAttribute(upper, lower));
                AddRune(column, row, UpperHalfBlock);
            }
        }

        return true;
    }
}
