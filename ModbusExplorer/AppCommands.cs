using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.Hosting;

namespace ModbusExplorer;

// ReSharper disable once UnusedType.Global
public class AppCommands : IStonehengeAppCommands
{
    // ReSharper disable once UnusedMember.Global
    public void WindowResized(AppSession session, int width, int height)
    {
        Program.AppState["WindowSize"].Set("Width", width);
        Program.AppState["WindowSize"].Set("Height", height);
    }
}