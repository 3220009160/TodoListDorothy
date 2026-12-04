using System;
using System.Runtime.InteropServices;
using System.Text;

namespace DesktopTodo
{
    internal static class NativeDesktop
    {
        internal delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr parameter);
        [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] internal struct WindowPosition { public IntPtr Window, After; public int X, Y, Width, Height; public uint Flags; }
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll", SetLastError=true)] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll", EntryPoint="GetWindowLongPtrW")] private static extern IntPtr GetLong64(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongPtrW", SetLastError=true)] private static extern IntPtr SetLong64(IntPtr hwnd, int index, IntPtr value);
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")] private static extern int GetLong32(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongW", SetLastError=true)] private static extern int SetLong32(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder value, int length);
        [DllImport("kernel32.dll")] private static extern void SetLastError(uint code);

        private static long GetLong(IntPtr hwnd, int index) { return IntPtr.Size == 8 ? GetLong64(hwnd, index).ToInt64() : GetLong32(hwnd, index); }
        private static void SetLong(IntPtr hwnd, int index, long value)
        {
            SetLastError(0);
            IntPtr previous = IntPtr.Size == 8 ? SetLong64(hwnd, index, new IntPtr(value)) : new IntPtr(SetLong32(hwnd, index, unchecked((int)value)));
            int error = Marshal.GetLastWin32Error();
            if (previous == IntPtr.Zero && error != 0) throw new System.ComponentModel.Win32Exception(error,"SetWindowLong index="+index+" hwnd="+hwnd+" IsWindow="+IsWindow(hwnd));
        }

        private static string ClassName(IntPtr hwnd)
        { StringBuilder text = new StringBuilder(256); GetClassName(hwnd, text, text.Capacity); return text.ToString(); }

        internal static IntPtr DesktopHost()
        {
            IntPtr found = IntPtr.Zero;
            EnumWindows(delegate(IntPtr window, IntPtr p)
            {
                string cls = ClassName(window);
                if ((cls == "Progman" || cls == "WorkerW") && FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
                { found = window; return false; }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        internal static void Attach(IntPtr hwnd, IntPtr host)
        {
            if (host == IntPtr.Zero) throw new InvalidOperationException(Strings.Get("DesktopNotFound"));
            // Own the popup by Explorer, while retaining a top-level layered surface.
            // WPF layered child windows do not reliably compose above wallpaper on Windows 11.
            long style = GetLong(hwnd, -16);
            SetLong(hwnd, -16, (style & ~0x40000000L) | 0x80000000L);
            SetLong(hwnd, -20, (GetLong(hwnd, -20) | 0x80L) & ~0x40008L);
            SetLong(hwnd, -8, host.ToInt64());
            if (GetParent(hwnd) != host) throw new InvalidOperationException(Strings.Get("DesktopAttachFailed"));
            SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0020);
        }

        internal static void Move(IntPtr hwnd, int screenX, int screenY)
        {
            if (!SetWindowPos(hwnd, IntPtr.Zero, screenX, screenY, 0, 0, 0x0001 | 0x0004 | 0x0010))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
