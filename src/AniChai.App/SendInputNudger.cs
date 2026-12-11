using System.Runtime.InteropServices;
using AniChai.Core;

namespace AniChai.App;

/// <summary>Moves the cursor ~3 px right and back using real relative SendInput mouse events.</summary>
public class SendInputNudger : IMouseNudger
{
    const uint INPUT_MOUSE = 0, MOUSEEVENTF_MOVE = 0x0001;

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public MOUSEINPUT mi; }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint n, INPUT[] inputs, int size);

    static void Move(int dx) =>
        SendInput(1, new[] { new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dx = dx, dwFlags = MOUSEEVENTF_MOVE } } },
                  Marshal.SizeOf<INPUT>());

    public void Nudge()
    {
        Move(3);
        Thread.Sleep(50);
        Move(-3);
    }
}
