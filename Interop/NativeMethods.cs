using System.Runtime.InteropServices;

namespace PMG.CharacterInserter.Interop;

internal static class NativeMethods
{
	internal const uint INPUT_KEYBOARD = 1;

	internal const uint KEYEVENTF_KEYUP = 0x0002;
	internal const uint KEYEVENTF_UNICODE = 0x0004;

	[DllImport("user32.dll", SetLastError = true)]
	internal static extern uint SendInput(
		uint cInputs,
		[In] INPUT[] pInputs,
		int cbSize);

	[StructLayout(LayoutKind.Sequential)]
	internal struct INPUT
	{
		public uint type;
		public INPUTUNION data;
	}

	[StructLayout(LayoutKind.Explicit)]
	internal struct INPUTUNION
	{
		[FieldOffset(0)]
		public MOUSEINPUT mi;

		[FieldOffset(0)]
		public KEYBDINPUT ki;

		[FieldOffset(0)]
		public HARDWAREINPUT hi;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct KEYBDINPUT
	{
		public ushort wVk;
		public ushort wScan;
		public uint dwFlags;
		public uint time;
		public nuint dwExtraInfo;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct MOUSEINPUT
	{
		public int dx;
		public int dy;
		public uint mouseData;
		public uint dwFlags;
		public uint time;
		public nuint dwExtraInfo;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct HARDWAREINPUT
	{
		public uint uMsg;
		public ushort wParamL;
		public ushort wParamH;
	}

	internal const int WH_KEYBOARD_LL = 13;

	internal const int WM_KEYDOWN = 0x0100;
	internal const int WM_KEYUP = 0x0101;
	internal const int WM_SYSKEYDOWN = 0x0104;
	internal const int WM_SYSKEYUP = 0x0105;

	internal const uint LLKHF_INJECTED = 0x10;

	internal delegate nint LowLevelKeyboardProc(
		int nCode,
		nint wParam,
		nint lParam);

	[StructLayout(LayoutKind.Sequential)]
	internal struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;
		public uint scanCode;
		public uint flags;
		public uint time;
		public nuint dwExtraInfo;
	}

	[DllImport("user32.dll", SetLastError = true)]
	internal static extern nint SetWindowsHookEx(
		int idHook,
		LowLevelKeyboardProc lpfn,
		nint hMod,
		uint dwThreadId);

	[DllImport("user32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool UnhookWindowsHookEx(
		nint hhk);

	[DllImport("user32.dll")]
	internal static extern nint CallNextHookEx(
		nint hhk,
		int nCode,
		nint wParam,
		nint lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode,
		SetLastError = true)]
	internal static extern nint GetModuleHandle(
		string? lpModuleName);

	internal const int GWL_EXSTYLE = -20;

	internal const int WS_EX_NOACTIVATE = 0x08000000;
	internal const int WS_EX_TOOLWINDOW = 0x00000080;
	internal const int WS_EX_APPWINDOW = 0x00040000;

	internal const int WM_MOUSEACTIVATE = 0x0021;
	internal const int MA_NOACTIVATE = 3;

	[DllImport("user32.dll", EntryPoint = "GetWindowLongW",
		SetLastError = true)]
	internal static extern int GetWindowLong(
		nint hWnd,
		int nIndex);

	[DllImport("user32.dll", EntryPoint = "SetWindowLongW",
		SetLastError = true)]
	internal static extern int SetWindowLong(
		nint hWnd,
		int nIndex,
		int dwNewLong);
}