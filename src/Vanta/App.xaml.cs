using System.Reflection;
using System.Windows;

namespace Vanta;

public partial class App : Application
{
}

internal static class AppInfo
{
    public const string Name = "Vanta V3";

    public static string Version
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return v is null ? "3.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}
