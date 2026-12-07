using System.Text;
using KirbyRainbow;
using Terminal.Gui.App;

if (Console.IsInputRedirected || Console.IsOutputRedirected)
{
    Console.Error.WriteLine("Run KirbyRainbow in an interactive terminal, such as Windows Terminal.");
    return 1;
}

Encoding originalEncoding = Console.OutputEncoding;

try
{
    Console.OutputEncoding = Encoding.UTF8;
    using IApplication app = Application.Create();
    app.Init();
    using RainbowView view = new();
    app.Run(view);
    return 0;
}
finally
{
    Console.OutputEncoding = originalEncoding;
}
