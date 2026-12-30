using DeejNG.Dialogs;
using DeejNG.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Input;

namespace DeejNG.Services
{
    /// <summary>
    /// Handles execution of button actions such as media control and mute toggling.
    /// </summary>
    public class ButtonActionHandler
    {

        #region Private Fields

        private const int KEYEVENTF_EXTENDEDKEY = 0x0001;

        private const int KEYEVENTF_KEYUP = 0x0002;

        private const uint KEYEVENTF_SCANCODE = 0x0008;

        private const uint MAPVK_VK_TO_VSC = 0x00;

        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;

        // Virtual key codes for media keys
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;

        private const byte VK_MEDIA_PREV_TRACK = 0xB1;

        private const byte VK_MEDIA_STOP = 0xB2;

        private readonly List<ChannelControl> _channelControls;

        #endregion Private Fields

        #region Public Constructors

        /// <summary>
        /// Initializes a new instance of the ButtonActionHandler class.
        /// </summary>
        /// <param name="channelControls">Reference to the channel controls for mute operations</param>
        public ButtonActionHandler(List<ChannelControl> channelControls)
        {
            _channelControls = channelControls ?? throw new ArgumentNullException(nameof(channelControls));
        }

        #endregion Public Constructors

        #region Public Methods

        /// <summary>
        /// Executes the specified button action.
        /// </summary>
        /// <param name="mapping">The button mapping to execute</param>
        /// <param name="isHoldAction">Whether this is the hold variant of a press/hold action</param>
        public void ExecuteAction(ButtonMapping mapping, bool isHoldAction = false)
        {
            if (mapping == null || mapping.Action == ButtonAction.None)
                return;



            try
            {
                switch (mapping.Action)
                {
                    case ButtonAction.MediaPlayPause:
                        SendMediaKey(VK_MEDIA_PLAY_PAUSE);
                        break;

                    case ButtonAction.MediaNext:
                        SendMediaKey(VK_MEDIA_NEXT_TRACK);
                        break;

                    case ButtonAction.MediaPrevious:
                        SendMediaKey(VK_MEDIA_PREV_TRACK);
                        break;

                    case ButtonAction.MediaStop:
                        SendMediaKey(VK_MEDIA_STOP);
                        break;

                    case ButtonAction.MuteChannel:
                        ToggleChannelMute(mapping.TargetChannelIndex);
                        break;

                    case ButtonAction.GlobalMute:
                        ToggleGlobalMute();
                        break;

                    case ButtonAction.ToggleInputOutput:
                        // Not currently implemented - InputMode is not in ChannelControl

                        break;

                    case ButtonAction.LaunchApp:
                        LaunchApp(mapping.CustomParameter);
                        break;

                    case ButtonAction.SendKey:
                        SendKeyPress(mapping.CustomParameter, isHoldAction);
                        break;

                    case ButtonAction.RunCommand:
                        RunCommand(mapping.CustomParameter, isHoldAction);
                        break;

                    case ButtonAction.TypeText:
                        TypeText(mapping.CustomParameter);
                        break;

                    default:

                        break;
                }
            }
            catch (Exception ex)
            {

            }
        }

        #endregion Public Methods

        #region Private Methods

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion data;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        private const int INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_SENDINPUT_KEYUP = 0x0002;

        /// <summary>
        /// Simulates a media key press.
        /// </summary>
        private void SendMediaKey(byte keyCode)
        {
            // Press the key
            keybd_event(keyCode, 0, KEYEVENTF_EXTENDEDKEY, UIntPtr.Zero);
            // Release the key
            keybd_event(keyCode, 0, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, UIntPtr.Zero);


        }

        private void LaunchApp(string? appPath)
        {
            if (string.IsNullOrWhiteSpace(appPath))
                return;

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = appPath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] LaunchApp: {ex.Message}");
            }
        }

        private void SendKeyPress(string? keyName, bool isHoldAction = false)
        {
            string? resolvedKey = ResolveKeyName(keyName, isHoldAction);
            if (string.IsNullOrWhiteSpace(resolvedKey))
                return;

            try
            {
                string normalizedKey = resolvedKey.Trim();
                if (!TryGetKeyboardInputData(normalizedKey, out int virtualKey, out ushort scanCode, out uint flags, out bool isExtended))
                {
                    Debug.WriteLine($"[WARNING] Unsupported key name: {resolvedKey}");
                    return;
                }

                var inputs = new[]
                {
                    new INPUT { type = INPUT_KEYBOARD, data = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)virtualKey, wScan = scanCode, dwFlags = flags } } },
                    new INPUT { type = INPUT_KEYBOARD, data = new InputUnion { ki = new KEYBDINPUT { wVk = (ushort)virtualKey, wScan = scanCode, dwFlags = flags | KEYEVENTF_SENDINPUT_KEYUP } } }
                };

                SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] SendKeyPress: {ex.Message}");
            }
        }

        private static string? ResolveKeyName(string? keyName, bool isHoldAction)
        {
            if (string.IsNullOrWhiteSpace(keyName))
                return null;

            string trimmed = keyName.Trim();
            string[] parts = trimmed.Split(new[] { "||" }, StringSplitOptions.None);
            if (parts.Length == 2)
            {
                return (isHoldAction ? parts[1] : parts[0]).Trim();
            }

            return trimmed;
        }

        private void RunCommand(string? command, bool isHoldAction = false)
        {
            string? resolvedCommand = ResolveRunCommand(command, isHoldAction);
            if (string.IsNullOrWhiteSpace(resolvedCommand))
                return;

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {resolvedCommand}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] RunCommand: {ex.Message}");
            }
        }

        private static string? ResolveRunCommand(string? command, bool isHoldAction)
        {
            if (string.IsNullOrWhiteSpace(command))
                return null;

            string trimmed = command.Trim();
            string[] parts = trimmed.Split(new[] { "||" }, StringSplitOptions.None);
            if (parts.Length == 2)
            {
                return (isHoldAction ? parts[1] : parts[0]).Trim();
            }

            return trimmed;
        }

        private void TypeText(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                System.Windows.Forms.SendKeys.SendWait(text);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] TypeText: {ex.Message}");
            }
        }

        public static bool TryParseKeyName(string? keyName, out Key key)
        {
            key = Key.None;
            if (string.IsNullOrWhiteSpace(keyName))
                return false;

            string normalized = keyName.Trim();
            if (normalized.StartsWith("{", StringComparison.Ordinal) && normalized.EndsWith("}", StringComparison.Ordinal))
            {
                normalized = normalized[1..^1];
            }

            if (Enum.TryParse(normalized, true, out Key parsedKey) && Enum.IsDefined(typeof(Key), parsedKey))
            {
                key = parsedKey;
                return true;
            }

            if (normalized.StartsWith("f", StringComparison.OrdinalIgnoreCase) && normalized.Length > 1)
            {
                if (int.TryParse(normalized.Substring(1), out int functionKeyNumber) && functionKeyNumber >= 1 && functionKeyNumber <= 24)
                {
                    key = functionKeyNumber switch
                    {
                        1 => Key.F1,
                        2 => Key.F2,
                        3 => Key.F3,
                        4 => Key.F4,
                        5 => Key.F5,
                        6 => Key.F6,
                        7 => Key.F7,
                        8 => Key.F8,
                        9 => Key.F9,
                        10 => Key.F10,
                        11 => Key.F11,
                        12 => Key.F12,
                        13 => Key.F13,
                        14 => Key.F14,
                        15 => Key.F15,
                        16 => Key.F16,
                        17 => Key.F17,
                        18 => Key.F18,
                        19 => Key.F19,
                        20 => Key.F20,
                        21 => Key.F21,
                        22 => Key.F22,
                        23 => Key.F23,
                        24 => Key.F24,
                        _ => Key.None
                    };

                    if (key != Key.None)
                        return true;
                }
            }

            switch (normalized.ToLowerInvariant())
            {
                case "space":
                    key = Key.Space;
                    return true;
                case "esc":
                case "escape":
                    key = Key.Escape;
                    return true;
                case "backspace":
                    key = Key.Back;
                    return true;
                case "enter":
                    key = Key.Enter;
                    return true;
                case "tab":
                    key = Key.Tab;
                    return true;
                case "win":
                case "windows":
                    key = Key.LWin;
                    return true;
                case "ctrl":
                    key = Key.LeftCtrl;
                    return true;
                case "alt":
                    key = Key.LeftAlt;
                    return true;
                case "shift":
                    key = Key.LeftShift;
                    return true;
                default:
                    return false;
            }
        }

        public static bool TryGetKeyboardInputData(string? keyName, out int virtualKey, out ushort scanCode, out uint flags, out bool isExtended)
        {
            virtualKey = 0;
            scanCode = 0;
            flags = 0;
            isExtended = false;

            if (string.IsNullOrWhiteSpace(keyName))
                return false;

            string normalizedKey = ResolveKeyName(keyName, false)?.Trim() ?? string.Empty;
            if (!TryParseKeyName(normalizedKey, out var key))
                return false;

            virtualKey = KeyInterop.VirtualKeyFromKey(key);
            if (virtualKey == 0)
                return false;

            scanCode = (ushort)MapVirtualKey((uint)virtualKey, MAPVK_VK_TO_VSC);
            if (scanCode == 0)
                scanCode = (ushort)virtualKey;

            flags = KEYEVENTF_SCANCODE;
            isExtended = virtualKey is 0x5B or 0x5C or 0x5D or 0x6F or 0x70 or 0x71 or 0x72 or 0x73 or 0x74 or 0x75 or 0x76 or 0x77 or 0x78 or 0x79 or 0x7A or 0x7B or 0x7C or 0x7D or 0x7E or 0x7F;
            if (isExtended)
                flags |= KEYEVENTF_EXTENDEDKEY;

            return true;
        }

        /// <summary>
        /// Toggles mute for a specific channel.
        /// </summary>
        private void ToggleChannelMute(int channelIndex)
        {
            if (channelIndex < 0 || channelIndex >= _channelControls.Count)
            {

                return;
            }

            var channel = _channelControls[channelIndex];
            bool newMuteState = !channel.IsMuted;
            channel.SetMuted(newMuteState, applyToAudio: true);


        }

        /// <summary>
        /// Toggles mute for all channels.
        /// </summary>
        private void ToggleGlobalMute()
        {
            // Determine if any channel is unmuted
            bool anyUnmuted = false;
            foreach (var channel in _channelControls)
            {
                if (!channel.IsMuted)
                {
                    anyUnmuted = true;
                    break;
                }
            }

            // If any channel is unmuted, mute all. Otherwise, unmute all.
            bool newMuteState = anyUnmuted;

            foreach (var channel in _channelControls)
            {
                channel.SetMuted(newMuteState, applyToAudio: true);
            }


        }

        #endregion Private Methods

    }
}
