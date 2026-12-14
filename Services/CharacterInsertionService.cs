using System.ComponentModel;
using System.Runtime.InteropServices;
using PMG.CharacterInserter.Interop;

namespace PMG.CharacterInserter.Services;

internal sealed class CharacterInsertionService
{
	public void Insert(string text)
	{
		ArgumentNullException.ThrowIfNull(text);

		if (text.Length == 0)
			return;

		var inputs = new NativeMethods.INPUT[text.Length * 2];

		for (var i = 0; i < text.Length; i++)
		{
			inputs[i * 2] = CreateInput(text[i], false);
			inputs[(i * 2) + 1] = CreateInput(text[i], true);
		}

		var sent = NativeMethods.SendInput(
			(uint)inputs.Length,
			inputs,
			Marshal.SizeOf<NativeMethods.INPUT>());

		if (sent != (uint)inputs.Length)
		{
			throw new Win32Exception(
				Marshal.GetLastWin32Error(),
				$"Sent {sent} of {inputs.Length} input events.");
		}
	}

	private static NativeMethods.INPUT CreateInput(
		char character,
		bool keyUp)
	{
		return new NativeMethods.INPUT
		{
			type = NativeMethods.INPUT_KEYBOARD,
			data = new NativeMethods.INPUTUNION
			{
				ki = new NativeMethods.KEYBDINPUT
				{
					wVk = 0,
					wScan = character,
					dwFlags = NativeMethods.KEYEVENTF_UNICODE |
						(keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0u),
					time = 0,
					dwExtraInfo = 0
				}
			}
		};
	}
}