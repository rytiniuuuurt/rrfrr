using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Hub7.Core.Services;

namespace Hub7.UI.Services
{
    public sealed class HotkeyService : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly IntPtr handle;
        private readonly HwndSource source;
        private readonly Dictionary<int, Action> callbacks;
        private readonly HashSet<int> registeredIds;

        public HotkeyService(Window window)
        {
            handle = new WindowInteropHelper(window).EnsureHandle();
            source = HwndSource.FromHwnd(handle);
            callbacks = new Dictionary<int, Action>();
            registeredIds = new HashSet<int>();
            if (source != null)
            {
                source.AddHook(Hook);
            }
        }

        public bool Register(int id, string gesture, Action callback)
        {
            if (registeredIds.Contains(id))
            {
                Unregister(id);
            }

            uint modifiers;
            uint virtualKey;
            if (!new HotkeyParser().TryParse(gesture, out modifiers, out virtualKey))
            {
                return false;
            }
            if (!RegisterHotKey(handle, id, modifiers, virtualKey))
            {
                return false;
            }

            registeredIds.Add(id);
            callbacks[id] = callback;
            return true;
        }

        public void Unregister(int id)
        {
            if (registeredIds.Remove(id))
            {
                UnregisterHotKey(handle, id);
            }
            callbacks.Remove(id);
        }

        public void UnregisterAll()
        {
            foreach (int id in new List<int>(registeredIds))
            {
                Unregister(id);
            }
        }

        public void Dispose()
        {
            UnregisterAll();
            if (source != null)
            {
                source.RemoveHook(Hook);
            }
        }

        private IntPtr Hook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int wmHotkey = 0x0312;
            if (message != wmHotkey)
            {
                return IntPtr.Zero;
            }

            int id = wParam.ToInt32();
            Action callback;
            if (callbacks.TryGetValue(id, out callback) && callback != null)
            {
                callback();
                handled = true;
            }
            return IntPtr.Zero;
        }
    }
}
