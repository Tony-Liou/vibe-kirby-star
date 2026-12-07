namespace KirbyRainbow;

internal sealed class SceneCamera
{
    public double Zoom { get; private set; } = 1;
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }

    public double WorldX(double screenX) => (screenX - OffsetX) / Zoom;
    public double WorldY(double screenY) => (screenY - OffsetY) / Zoom;

    public void PanBy(double deltaX, double deltaY)
    {
        OffsetX += deltaX;
        OffsetY += deltaY;
    }

    public void ZoomAt(double factor, double screenX, double screenY)
    {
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
