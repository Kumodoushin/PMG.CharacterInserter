using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using PMG.CharacterInserter.Interop;
using PMG.CharacterInserter.Models;
using PMG.CharacterInserter.Services;
using System.Windows.Input;
using System.Windows.Media;

namespace PMG.CharacterInserter;

public partial class MainWindow : Window
{
	private readonly SettingsService _settingsService = new();
	private readonly ApplicationSettings _settings;

	private readonly KeyboardHookService _keyboardHook = new();
	private readonly CharacterDecoder _decoder = new();
	private readonly CharacterInsertionService _inserter = new();
	private readonly TrayIconService _trayIcon = new();

	private readonly AltCodeInputService _altCodeInput;

	private bool _isDragging;
	private bool _isCapturing;

	private Point _dragStart;

	public MainWindow()
	{
		InitializeComponent();
		_settings = _settingsService.Load();

		RestoreWidgetPosition();

		Opacity = _settings.IdleOpacity;

		Loaded += (_, _) =>
		{
			if (!_settings.WidgetVisible)
				Hide();
		};
		_altCodeInput = new AltCodeInputService(_decoder);

		_altCodeInput.CaptureStarted += OnCaptureStarted;
		_altCodeInput.CaptureChanged += OnCaptureChanged;
		_altCodeInput.CaptureEnded += OnCaptureEnded;
		_altCodeInput.CharacterRequested += OnCharacterRequested;

		_keyboardHook.KeyboardEventReceived +=
			_altCodeInput.Process;

		_trayIcon.ExitRequested += () => Dispatch(Close);

		_trayIcon.ToggleVisibilityRequested +=
			() => Dispatch(ToggleVisibility);

		_keyboardHook.Start();
		Closing += (_, _) => SaveSettings();
		Closed += (_, _) =>
		{
			_keyboardHook.Dispose();
			_trayIcon.Dispose();
		};
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);

		var handle = new WindowInteropHelper(this).Handle;

		var style = NativeMethods.GetWindowLong(
			handle,
			NativeMethods.GWL_EXSTYLE);

		style |= NativeMethods.WS_EX_NOACTIVATE;
		style |= NativeMethods.WS_EX_TOOLWINDOW;
		style &= ~NativeMethods.WS_EX_APPWINDOW;

		NativeMethods.SetWindowLong(
			handle,
			NativeMethods.GWL_EXSTYLE,
			style);

		HwndSource.FromHwnd(handle)?.AddHook(WindowProc);
	}

	private nint WindowProc(
		nint hwnd,
		int msg,
		nint wParam,
		nint lParam,
		ref bool handled)
	{
		if (msg == NativeMethods.WM_MOUSEACTIVATE)
		{
			handled = true;
			return NativeMethods.MA_NOACTIVATE;
		}

		return 0;
	}

	private void OnCaptureStarted()
	{
		Dispatch(() =>
		{
			_isCapturing = true;
			UpdateOpacity();
		});
	}

	private void OnCaptureChanged(CharacterCaptureState state)
	{
		Dispatch(() =>
		{
			CodeText.Text = state.Code;

			CharacterText.Text = state.IsValid
				? state.Character
				: "?";

			CharacterText.Foreground = state.IsValid
				? Brushes.LightGreen
				: Brushes.LightCoral;
		});
	}

	private void OnCaptureEnded()
	{
		Dispatch(() =>
		{
			_isCapturing = false;

			CodeText.Text = "····";
			CharacterText.Text = "—";
			CharacterText.Foreground = Brushes.White;

			UpdateOpacity();
		});
	}

	private void OnCharacterRequested(string character)
	{
		Dispatch(() => _inserter.Insert(character));
	}

	private void UpdateOpacity()
	{
		var target = _isCapturing || _isDragging
			? _settings.ActiveOpacity
			: _settings.IdleOpacity;

		AnimateOpacity(target);
	}

	private void AnimateOpacity(double target)
	{
		var animation = new DoubleAnimation
		{
			From = Opacity,
			To = target,
			Duration = TimeSpan.FromMilliseconds(_settings.AnimationDurationMs),

			EasingFunction = new QuadraticEase
			{
				EasingMode = EasingMode.EaseOut
			}
		};

		BeginAnimation(
			OpacityProperty,
			animation,
			HandoffBehavior.SnapshotAndReplace);
	}

	private void Widget_MouseLeftButtonDown(
		object sender,
		MouseButtonEventArgs e)
	{
		_dragStart = e.GetPosition(this);

		_isDragging = WidgetSurface.CaptureMouse();

		UpdateOpacity();

		e.Handled = true;
	}

	private void Widget_MouseMove(
		object sender,
		MouseEventArgs e)
	{
		if (!_isDragging)
			return;

		if (e.LeftButton != MouseButtonState.Pressed)
		{
			EndDrag();
			return;
		}

		var position = e.GetPosition(this);

		Left += position.X - _dragStart.X;
		Top += position.Y - _dragStart.Y;
	}

	private void Widget_MouseLeftButtonUp(
		object sender,
		MouseButtonEventArgs e)
	{
		EndDrag();

		e.Handled = true;
	}

	private void Widget_LostMouseCapture(
		object sender,
		MouseEventArgs e)
	{
		_isDragging = false;

		UpdateOpacity();
	}
	private void EndDrag()
	{
		_isDragging = false;

		WidgetSurface.ReleaseMouseCapture();

		UpdateOpacity();

		SaveSettings();
	}

	private void ToggleVisibility()
	{
		if (IsVisible)
			Hide();
		else
			Show();

		SaveSettings();
	}

	private void Dispatch(Action action)
	{
		Dispatcher.BeginInvoke(
			DispatcherPriority.Background,
			action);
	}
	private void RestoreWidgetPosition()
	{
		var workArea = SystemParameters.WorkArea;

		Left = workArea.Right - Width - 12;
		Top = workArea.Bottom - Height - 12;

		if (_settings.WidgetLeft is not double left ||
			_settings.WidgetTop is not double top)
		{
			return;
		}

		var virtualScreen = new Rect(
			SystemParameters.VirtualScreenLeft,
			SystemParameters.VirtualScreenTop,
			SystemParameters.VirtualScreenWidth,
			SystemParameters.VirtualScreenHeight);

		var widgetBounds = new Rect(
			left,
			top,
			Width,
			Height);

		if (virtualScreen.Contains(widgetBounds))
		{
			Left = left;
			Top = top;
		}
	}
	private void SaveSettings()
	{
		_settings.WidgetLeft = Left;
		_settings.WidgetTop = Top;
		_settings.WidgetVisible = IsVisible;

		_settingsService.Save(_settings);
	}
}