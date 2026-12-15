using System.Runtime.InteropServices;
using AniChai.Core;

namespace AniChai.App;

/// <summary>
/// Real input via SendInput: a visible mouse move (~15 px right in steps, then back)
/// plus a harmless F15 key press, so remote-session clients (Citrix) count it as activity.
/// </summary>
public class SendInputNudger : IMouseNudger
{
    const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
    const uint MOUSEEVENTF_MOVE = 0x0001, KEYEVENTF_KEYUP = 0x0002;
    const ushort VK_F15 = 0x7E;

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Explicit)]
    struct INPUT
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public MOUSEINPUT mi;   // win-x64 only: union starts at offset 8
        [FieldOffset(8)] public KEYBDINPUT ki;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint n, INPUT[] inputs, int size);

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int x, y; }

    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);

    static void Send(INPUT i) => SendInput(1, new[] { i }, Marshal.SizeOf<INPUT>());

    static void Move(int dx) =>
        Send(new INPUT { type = INPUT_MOUSE, mi = new MOUSEINPUT { dx = dx, dwFlags = MOUSEEVENTF_MOVE } });

    static void Key(ushort vk, uint flags) =>
        Send(new INPUT { type = INPUT_KEYBOARD, ki = new KEYBDINPUT { wVk = vk, dwFlags = flags } });

    public void Nudge()
    {
        GetCursorPos(out var origin);
        for (int i = 0; i < 5; i++) { Move(3); Thread.Sleep(20); }
        Thread.Sleep(100);
        for (int i = 0; i < 5; i++) { Move(-3); Thread.Sleep(20); }
        SetCursorPos(origin.x, origin.y); // mouse acceleration can leave a small drift; restore exactly
        Key(VK_F15, 0);
        Thread.Sleep(30);
        Key(VK_F15, KEYEVENTF_KEYUP);
    }
}
