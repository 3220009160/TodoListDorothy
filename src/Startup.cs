using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace DesktopTodo
{
    internal static class Startup
    {
        private static string ShortcutPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "DesktopTodo.lnk"); } }
        internal static string Executable { get { return Assembly.GetExecutingAssembly().Location; } }
        private static object OpenShell() { return Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); }
        private static object Shortcut(object shell) { return shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { ShortcutPath }); }
        private static object Get(object obj, string key) { return obj.GetType().InvokeMember(key, BindingFlags.GetProperty, null, obj, null); }
        private static void Put(object obj, string key, object value) { obj.GetType().InvokeMember(key, BindingFlags.SetProperty, null, obj, new object[] { value }); }
        internal static bool Enabled()
        {
            if (!File.Exists(ShortcutPath)) return false;
            object shell = null, link = null;
            try
            {
                shell = OpenShell(); link = Shortcut(shell);
                return String.Equals((string)Get(link, "TargetPath"), Executable, StringComparison.OrdinalIgnoreCase);
            }
            finally { if (link != null) Marshal.FinalReleaseComObject(link); if (shell != null) Marshal.FinalReleaseComObject(shell); }
        }
        internal static void SetEnabled(bool enabled)
        {
            if (!enabled) { if (Enabled()) File.Delete(ShortcutPath); return; }
            object shell = null, link = null;
            try
            {
                shell = OpenShell(); link = Shortcut(shell);
                Put(link, "TargetPath", Executable); Put(link, "WorkingDirectory", AppDomain.CurrentDomain.BaseDirectory);
                Put(link, "Description", Strings.Get("ShortcutDescription")); Put(link, "WindowStyle", 7);
                link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            finally { if (link != null) Marshal.FinalReleaseComObject(link); if (shell != null) Marshal.FinalReleaseComObject(shell); }
        }
    }
}
