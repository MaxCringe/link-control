using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace LinkControl.Core
{
    internal static class InputInjector
    {
        private static readonly int[] ExtendedKeys =
        {
            0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28,
            0x2D, 0x2E, 0x90, 0x91, 0xA3, 0xA5, 0x5B, 0x5C
        };

        public static void Mouse(byte act, byte btn, int nx, int ny, short wheel)
        {
            INPUT input = new INPUT();
            input.type = Win32.INPUT_MOUSE;
            input.u.mi.dx = nx;
            input.u.mi.dy = ny;

            uint flags = Win32.MOUSEEVENTF_ABSOLUTE | Win32.MOUSEEVENTF_VIRTUALDESK;
            if (act == 0)
            {
                flags |= Win32.MOUSEEVENTF_MOVE;
            }
            else if (act == 1)
            {
                flags |= Win32.MOUSEEVENTF_MOVE | DownFlag(btn);
            }
            else if (act == 2)
            {
                flags |= Win32.MOUSEEVENTF_MOVE | UpFlag(btn);
            }
            else if (act == 3)
            {
                flags = Win32.MOUSEEVENTF_WHEEL;
                input.u.mi.mouseData = wheel;
            }
            input.u.mi.dwFlags = flags;

            INPUT[] batch = new INPUT[1];
            batch[0] = input;
            Win32.SendInput(1, batch, Marshal.SizeOf(typeof(INPUT)));
        }

        private static uint DownFlag(byte button)
        {
            if (button == 2) return Win32.MOUSEEVENTF_RIGHTDOWN;
            if (button == 3) return Win32.MOUSEEVENTF_MIDDLEDOWN;
            return Win32.MOUSEEVENTF_LEFTDOWN;
        }

        private static uint UpFlag(byte button)
        {
            if (button == 2) return Win32.MOUSEEVENTF_RIGHTUP;
            if (button == 3) return Win32.MOUSEEVENTF_MIDDLEUP;
            return Win32.MOUSEEVENTF_LEFTUP;
        }

        public static void Key(byte act, int vk, int mods, string text)
        {
            if (act == 2)
            {
                if (!string.IsNullOrEmpty(text)) SendText(text);
                return;
            }

            INPUT input = new INPUT();
            input.type = Win32.INPUT_KEYBOARD;
            input.u.ki.wVk = (ushort)vk;
            input.u.ki.wScan = 0;
            uint flags = act == 1 ? Win32.KEYEVENTF_KEYUP : 0;
            if (IsExtended(vk)) flags |= Win32.KEYEVENTF_EXTENDEDKEY;
            input.u.ki.dwFlags = flags;

            INPUT[] batch = new INPUT[1];
            batch[0] = input;
            Win32.SendInput(1, batch, Marshal.SizeOf(typeof(INPUT)));
        }

        public static void Combo(params int[] keys)
        {
            if (keys == null || keys.Length == 0) return;
            List<INPUT> batch = new List<INPUT>();
            for (int i = 0; i < keys.Length; i++)
            {
                INPUT down = new INPUT();
                down.type = Win32.INPUT_KEYBOARD;
                down.u.ki.wVk = (ushort)keys[i];
                if (IsExtended(keys[i])) down.u.ki.dwFlags = Win32.KEYEVENTF_EXTENDEDKEY;
                batch.Add(down);
            }
            for (int i = keys.Length - 1; i >= 0; i--)
            {
                INPUT up = new INPUT();
                up.type = Win32.INPUT_KEYBOARD;
                up.u.ki.wVk = (ushort)keys[i];
                uint flags = Win32.KEYEVENTF_KEYUP;
                if (IsExtended(keys[i])) flags |= Win32.KEYEVENTF_EXTENDEDKEY;
                up.u.ki.dwFlags = flags;
                batch.Add(up);
            }
            INPUT[] array = batch.ToArray();
            Win32.SendInput((uint)array.Length, array, Marshal.SizeOf(typeof(INPUT)));
        }

        private static void SendText(string text)
        {
            List<INPUT> batch = new List<INPUT>(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                INPUT down = new INPUT();
                down.type = Win32.INPUT_KEYBOARD;
                down.u.ki.wVk = 0;
                down.u.ki.wScan = text[i];
                down.u.ki.dwFlags = Win32.KEYEVENTF_UNICODE;
                batch.Add(down);

                INPUT up = new INPUT();
                up.type = Win32.INPUT_KEYBOARD;
                up.u.ki.wVk = 0;
                up.u.ki.wScan = text[i];
                up.u.ki.dwFlags = Win32.KEYEVENTF_UNICODE | Win32.KEYEVENTF_KEYUP;
                batch.Add(up);
            }
            INPUT[] array = batch.ToArray();
            Win32.SendInput((uint)array.Length, array, Marshal.SizeOf(typeof(INPUT)));
        }

        private static bool IsExtended(int vk)
        {
            for (int i = 0; i < ExtendedKeys.Length; i++)
            {
                if (ExtendedKeys[i] == vk) return true;
            }
            return false;
        }
    }
}
