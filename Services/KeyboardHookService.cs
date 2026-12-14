using System.ComponentModel;
using System.Runtime.InteropServices;
using PMG.CharacterInserter.Interop;
using PMG.CharacterInserter.Models;

namespace PMG.CharacterInserter.Services;

internal sealed class KeyboardHookService : IDisposable
{
	private readonly NativeMethods.LowLevelKeyboardProc _callback;

	private nint _hook;
	private bool _disposed;

	public event Action<KeyboardEvent>? KeyboardEventReceived;

	public bool IsRunning => _hook != 0;

	public KeyboardHookService()
	{
		_callback = HookCallback;
	}

	public void Start()
	{
		ObjectDisposedException.ThrowIf(_disposed, this);

		if (IsRunning)
			return;

		_hook = NativeMethods.SetWindowsHookEx(
			NativeMethods.WH_KEYBOARD_LL,
			_callback,
			NativeMethods.GetModuleHandle(null),
			0);

		if (_hook == 0)
			throw new Win32Exception(
				Marshal.GetLastWin32Error());
	}

	public void Stop()
	{
		if (!IsRunning)
			return;

		if (!NativeMethods.UnhookWindowsHookEx(_hook))
			throw new Win32Exception(
				Marshal.GetLastWin32Error());

		_hook = 0;
	}

	private nint HookCallback(
		int nCode,
		nint wParam,
		nint lParam)
	{
		if (nCode >= 0)
		{
			try
			{
				var data = Marshal.PtrToStructure<
					NativeMethods.KBDLLHOOKSTRUCT>(lParam);

				var message = (int)wParam;

				var keyboardEvent = new KeyboardEvent
				{
					VirtualKey = data.vkCode,
					ScanCode = data.scanCode,

					IsKeyDown = message is
						NativeMethods.WM_KEYDOWN or
						NativeMethods.WM_SYSKEYDOWN,

					IsInjected =
						(data.flags &
						 NativeMethods.LLKHF_INJECTED) != 0
				};

				KeyboardEventReceived?.Invoke(keyboardEvent);

				if (keyboardEvent.Handled)
					return 1;
			}
			catch (Exception exception)
			{
				System.Diagnostics.Debug.WriteLine(exception);
			}
		}

		return NativeMethods.CallNextHookEx(
			_hook,
			nCode,
			wParam,
			lParam);
	}

	public void Dispose()
	{
		if (_disposed)
			return;

		Stop();
		_disposed = true;
	}
}