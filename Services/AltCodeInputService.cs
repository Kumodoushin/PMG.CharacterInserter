using System.Text;
using PMG.CharacterInserter.Models;

namespace PMG.CharacterInserter.Services;

internal sealed class AltCodeInputService
{
	private const uint VK_RMENU = 0xA5;

	private const uint VK_LCONTROL = 0xA2;
	private const uint VK_RCONTROL = 0xA3;
	private const uint VK_LSHIFT = 0xA0;
	private const uint VK_RSHIFT = 0xA1;
	private const uint VK_LMENU = 0xA4;
	private const uint VK_LWIN = 0x5B;
	private const uint VK_RWIN = 0x5C;

	private const uint VK_ESCAPE = 0x1B;
	private const uint VK_BACK = 0x08;

	private const uint VK_0 = 0x30;
	private const uint VK_9 = 0x39;

	private const uint ALTGR_CTRL_SCAN = 0x21D;

	private enum InputState
	{
		Idle,
		AltPressed,
		Capturing,
		Bypass
	}

	private readonly CharacterDecoder _decoder;
	private readonly StringBuilder _buffer = new();

	private readonly HashSet<uint> _suppressedKeys = new();
	private readonly HashSet<uint> _physicalModifiers = new();

	private InputState _state = InputState.Idle;

	public event Action<string>? CharacterRequested;
	public event Action? CaptureStarted;
	public event Action<CharacterCaptureState>? CaptureChanged;
	public event Action? CaptureEnded;
	private void NotifyCaptureChanged()
	{
		var code = _buffer.ToString();
		var mode = CharacterCodeMode.AltCode;

		var isValid = _decoder.TryDecode(
			code,
			mode,
			out var character);

		var state = new CharacterCaptureState(
			code,
			mode,
			isValid ? character : null);

		CaptureChanged?.Invoke(state);
	}
	public AltCodeInputService(CharacterDecoder decoder)
	{
		_decoder = decoder;
	}

	public void Process(KeyboardEvent e)
	{
		if (e.IsInjected)
			return;

		if (IsSyntheticControl(e))
			return;

		if (IsPhysicalModifier(e.VirtualKey))
		{
			ProcessModifier(e);
			return;
		}

		if (!e.IsKeyDown)
		{
			ProcessKeyUp(e);
			return;
		}

		ProcessKeyDown(e);
	}

	private void ProcessKeyDown(KeyboardEvent e)
	{
		if (_suppressedKeys.Contains(e.VirtualKey))
		{
			e.Handled = true;
			return;
		}

		if (e.VirtualKey == VK_RMENU)
		{
			if (_state == InputState.Idle)
			{
				_state = _physicalModifiers.Count == 0
					? InputState.AltPressed
					: InputState.Bypass;
			}

			return;
		}

		if (_state is InputState.Idle or InputState.Bypass)
			return;

		if (e.VirtualKey is >= VK_0 and <= VK_9)
		{
			var isStarting = _state == InputState.AltPressed;

			_state = InputState.Capturing;

			_buffer.Append(
				(char)('0' + e.VirtualKey - VK_0));

			Suppress(e);

			if (isStarting)
				CaptureStarted?.Invoke();

			NotifyCaptureChanged();

			return;
		}

		if (_state == InputState.Capturing)
		{
			switch (e.VirtualKey)
			{
				case VK_BACK:

					if (_buffer.Length > 0)
						_buffer.Length--;

					Suppress(e);

					NotifyCaptureChanged();

					return;

				case VK_ESCAPE:

					Cancel();
					Suppress(e);
					return;
			}
		}

		Cancel();
	}

	private void ProcessKeyUp(KeyboardEvent e)
	{
		if (_suppressedKeys.Remove(e.VirtualKey))
		{
			e.Handled = true;
			return;
		}

		if (e.VirtualKey == VK_RMENU)
			Complete();
	}

	private void ProcessModifier(KeyboardEvent e)
	{
		if (e.IsKeyDown)
		{
			_physicalModifiers.Add(e.VirtualKey);

			if (_state != InputState.Idle)
				Cancel();
		}
		else
		{
			_physicalModifiers.Remove(e.VirtualKey);
		}
	}

	private static bool IsSyntheticControl(KeyboardEvent e)
	{
		return e.VirtualKey == VK_LCONTROL
			&& e.ScanCode == ALTGR_CTRL_SCAN;
	}

	private static bool IsPhysicalModifier(uint virtualKey)
	{
		return virtualKey is
			VK_LCONTROL or VK_RCONTROL or
			VK_LSHIFT or VK_RSHIFT or
			VK_LMENU or VK_LWIN or VK_RWIN;
	}

	private void Suppress(KeyboardEvent e)
	{
		_suppressedKeys.Add(e.VirtualKey);
		e.Handled = true;
	}

	private void Cancel()
	{
		var wasCapturing = _state == InputState.Capturing;

		_buffer.Clear();
		_state = InputState.Bypass;

		if (wasCapturing)
			CaptureEnded?.Invoke();
	}

	private void Complete()
	{
		var wasCapturing =
			_state == InputState.Capturing;

		var shouldInsert =
			wasCapturing &&
			_buffer.Length > 0 &&
			_physicalModifiers.Count == 0;

		var code = _buffer.ToString();

		_buffer.Clear();
		_state = InputState.Idle;

		if (wasCapturing)
			CaptureEnded?.Invoke();

		if (!shouldInsert)
			return;

		if (_decoder.TryDecode(
			code,
			CharacterCodeMode.AltCode,
			out var character))
		{
			CharacterRequested?.Invoke(character);
		}
	}
}