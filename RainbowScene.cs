using Terminal.Gui.Drawing;

namespace KirbyRainbow;

internal sealed class RainbowScene
{
    private static readonly Color SkyTop = new(12, 12, 37);
    private static readonly Color SkyMiddle = new(20, 17, 53);
    private static readonly Color SkyBottom = new(30, 21, 64);
    private static readonly Color Starlight = new(255, 246, 205);
    private static readonly Color DistantStar = new(102, 117, 180);
    private static readonly Color PinkOutline = new(170, 45, 104);
    private static readonly Color Pink = new(255, 153, 202);
    private static readonly Color PinkHighlight = new(255, 195, 223);
    private static readonly Color PinkShadow = new(238, 105, 167);
    private static readonly Color Cheek = new(255, 91, 143);
    private static readonly Color FootOutline = new(162, 34, 83);
    private static readonly Color Foot = new(240, 64, 113);
    private static readonly Color Eye = new(29, 24, 65);
    private static readonly Color EyeBlue = new(65, 98, 191);
    private static readonly Color GoldOutline = new(235, 142, 35);
    private static readonly Color Gold = new(255, 214, 64);
    private static readonly Color GoldHighlight = new(255, 241, 134);
    private static readonly Color[] Rainbow =
    [
        new(255, 83, 119),
        new(255, 157, 73),
        new(255, 224, 89),
        new(100, 222, 139),
        new(81, 210, 235),
        new(106, 137, 255),
        new(192, 119, 255)
    ];

    private readonly Color?[] _pixels;
    private readonly RainbowWake _wake;
    private readonly int _width;
    private readonly int _height;
    private readonly int _scale;
    private readonly double _waveBoost;
    private readonly int _spriteWidth;
    private readonly int _spriteHeight;
    private int _riderX;
    private int _riderLeft;
    private int _riderTop;
    private int _starY;
    private double _seconds;
    private double _starDrift;

    public RainbowScene(int width, int height, RainbowWake wake)
    {
        _wake = wake;
        _width = Math.Max(0, width);
        _height = Math.Max(0, height);
        _scale = Math.Clamp(Math.Min(_width / 90, _height / 66), 1, 3);
        _waveBoost = Math.Min(16 * _scale, _height * 0.25);
        _spriteWidth = 28 * _scale + 1;
        _spriteHeight = 36 * _scale + 1;
        _pixels = new Color?[_spriteWidth * _spriteHeight];
    }

    public Color Sample(double x, double y)
    {
        x = Math.Floor(x);
        y = Math.Floor(y);
        double spriteX = x - _riderLeft;
        double spriteY = y - _riderTop;
        if (spriteX >= 0 && spriteX < _spriteWidth && spriteY >= 0 && spriteY < _spriteHeight
            && _pixels[(int)spriteY * _spriteWidth + (int)spriteX] is { } rider)
        {
            return rider;
        }

        if (x <= _riderX)
        {
            double distance = _riderX - x;
            double delay = distance / (RainbowWake.TravelSpeed * _scale);
            double strength = _wake.StrengthAt(_seconds - delay);
            // Anchor the trail to the star even when the first exposed crest is tall.
            double attachment = Math.Min(1, distance / (13 * _scale));
            double amplitude = 2 * _scale + _waveBoost * strength * attachment;
            double top = _starY - 3 * _scale
                + Math.Round(Math.Sin(distance * 0.1 / _scale - _seconds * 3) * amplitude
                    + Math.Min(distance * 0.035, 6 * _scale));
            double bandY = y - top;
            if (bandY >= 0 && bandY < Rainbow.Length * _scale)
            {
                return Rainbow[(int)bandY / _scale];
            }

            if (y == top - 2 * _scale && Math.Floor(x + _seconds * 24) % (17 * _scale) == 0)
            {
                return Starlight;
            }
        }

        return SampleSky(x, y);
    }

    public void Render(double seconds)
    {
        _seconds = seconds;
        _starDrift = Math.Floor(seconds * 5);
        Array.Clear(_pixels);

        _riderX = KeepInView((int)Math.Round(_width * (0.62 + 0.07 * Math.Sin(seconds * 0.7))),
            14 * _scale, _width);
        int yCenter = KeepInView((int)Math.Round(_height * 0.48 + Math.Sin(seconds * 2.4) * 2 * _scale),
            18 * _scale, _height);
        _starY = yCenter + 5 * _scale;
        _riderLeft = _riderX - 14 * _scale;
        _riderTop = yCenter - 18 * _scale;
        DrawRider(14 * _scale, 18 * _scale, _scale, seconds);
    }

    private Color SampleSky(double x, double y)
    {
        Color sky = y < _height / 3 ? SkyTop : y < _height * 2 / 3 ? SkyMiddle : SkyBottom;
        double driftingX = x + _starDrift;
        double cellX = Math.Floor(driftingX / 16);
        double cellY = Math.Floor(y / 12);

        // World-cell hashing keeps stars continuous across canvas edges, including negative coordinates.
        uint seed = unchecked((uint)(int)cellX * 0x9E3779B9u ^ (uint)(int)cellY * 0x85EBCA6Bu);
        seed ^= seed >> 16;
        seed = unchecked(seed * 0x7FEB352Du);
        seed ^= seed >> 15;
        double dx = driftingX - cellX * 16 - (2 + seed % 12);
        double dy = y - cellY * 12 - (2 + (seed >> 8) % 8);
        if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1)
        {
            return sky;
        }

        bool bright = Math.Sin(_seconds * 2.5 + seed % 1024 * 0.03) > 0.5;
        if (dx == 0 && dy == 0)
        {
            return bright ? Starlight : DistantStar;
        }

        if (bright && seed % 5 == 0 && (dx == 0 || dy == 0))
        {
            return DistantStar;
        }

        return sky;
    }

    private void DrawRider(int x, int y, int scale, double seconds)
    {
        DrawStar(x, y + 5 * scale, 13 * scale, GoldOutline);
        DrawStar(x, y + 5 * scale, 11 * scale, Gold);
        Ellipse(x - 3 * scale, y + 4 * scale, 3 * scale, 2 * scale, GoldHighlight);

        Ellipse(x - 9 * scale, y - 6 * scale, 4 * scale, 3 * scale, PinkOutline);
        Ellipse(x - 9 * scale, y - 7 * scale, 3 * scale, 2 * scale, Pink);
        int wave = (int)Math.Round(Math.Sin(seconds * 5));
        Ellipse(x + 8 * scale, y - (8 + wave) * scale, 4 * scale, 3 * scale, PinkOutline);
        Ellipse(x + 8 * scale, y - (9 + wave) * scale, 3 * scale, 2 * scale, Pink);

        Ellipse(x, y - 7 * scale, 9 * scale, 8 * scale, PinkOutline);
        Ellipse(x, y - 7 * scale, 8 * scale, 7 * scale, PinkShadow);
        Ellipse(x, y - 8 * scale, 8 * scale, 6 * scale, Pink);
        Ellipse(x - 3 * scale, y - 11 * scale, 3 * scale, scale, PinkHighlight);

        Ellipse(x - 5 * scale, y, 4 * scale, 2 * scale, FootOutline);
        Ellipse(x - 5 * scale, y - scale, 3 * scale, scale, Foot);
        Ellipse(x + 5 * scale, y, 4 * scale, 2 * scale, FootOutline);
        Ellipse(x + 5 * scale, y - scale, 3 * scale, scale, Foot);

        bool blink = seconds % 4.8 > 4.6;
        foreach (int eyeX in new[] { x + scale, x + 5 * scale })
        {
            if (blink)
            {
                Rectangle(eyeX - scale, y - 8 * scale, 2 * scale, scale, Eye);
            }
            else
            {
                Rectangle(eyeX - scale, y - 11 * scale, 2 * scale, 5 * scale, Eye);
                Rectangle(eyeX - scale, y - 8 * scale, scale, 2 * scale, EyeBlue);
                Rectangle(eyeX - scale, y - 11 * scale, scale, 2 * scale, Starlight);
            }
        }

        Ellipse(x - 3 * scale, y - 5 * scale, 2 * scale, scale, Cheek);
        Ellipse(x + 7 * scale, y - 5 * scale, scale, scale, Cheek);
        Ellipse(x + 3 * scale, y - 4 * scale, scale, scale, PinkOutline);
        Pixel(x + 3 * scale, y - 4 * scale, Cheek);
    }

    private void DrawStar(int centerX, int centerY, int radius, Color color)
    {
        Span<double> verticesX = stackalloc double[10];
        Span<double> verticesY = stackalloc double[10];
        for (int i = 0; i < 10; i++)
        {
            double angle = -Math.PI / 2 + i * Math.PI / 5;
            double distance = i % 2 == 0 ? radius : radius * 0.46;
            verticesX[i] = centerX + Math.Cos(angle) * distance;
            verticesY[i] = centerY + Math.Sin(angle) * distance;
        }

        for (int y = Math.Max(0, centerY - radius); y <= Math.Min(_spriteHeight - 1, centerY + radius); y++)
        {
            for (int x = Math.Max(0, centerX - radius); x <= Math.Min(_spriteWidth - 1, centerX + radius); x++)
            {
                bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    if ((verticesY[i] > y) != (verticesY[j] > y)
                        && x < (verticesX[j] - verticesX[i]) * (y - verticesY[i])
                            / (verticesY[j] - verticesY[i]) + verticesX[i])
                    {
                        inside = !inside;
                    }
                }

                if (inside)
                {
                    Pixel(x, y, color);
                }
            }
        }
    }

    private void Ellipse(int centerX, int centerY, int radiusX, int radiusY, Color color)
    {
        for (int y = -radiusY; y <= radiusY; y++)
        {
            for (int x = -radiusX; x <= radiusX; x++)
            {
                if ((double)x * x / (radiusX * radiusX) + (double)y * y / (radiusY * radiusY) <= 1)
                {
                    Pixel(centerX + x, centerY + y, color);
                }
            }
        }
    }

    private void Rectangle(int left, int top, int width, int height, Color color)
    {
        for (int y = top; y < top + height; y++)
        {
            for (int x = left; x < left + width; x++)
            {
                Pixel(x, y, color);
            }
        }
    }

    private void Pixel(int x, int y, Color color)
    {
        if ((uint)x < (uint)_spriteWidth && (uint)y < (uint)_spriteHeight)
        {
            _pixels[y * _spriteWidth + x] = color;
        }
    }

    private static int KeepInView(int value, int margin, int size) =>
        size > margin * 2 ? Math.Clamp(value, margin, size - margin - 1) : size / 2;
}
