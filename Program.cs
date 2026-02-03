using OpenTK.Windowing.Desktop;
using OpenTK.Mathematics;

namespace VREducation
{
    internal static class Program
    {
        static void Main()
        {
            var native = new NativeWindowSettings()
            {
                Size = new Vector2i(2560, 1440),
                Title = "VR Education Platform"
            };

            using var window = new VREducationWindow(
                GameWindowSettings.Default,
                native
            );

            window.Run();
        }
    }
}