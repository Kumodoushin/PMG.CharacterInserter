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
	private const double IdleOpacity = 0.4;
	private const double ActiveOpacity = 1.0;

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

		var workArea = SystemParameters.WorkArea;

		Left = workArea.Right - Width - 12;
		Top = workArea.Bottom - Height - 12;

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
			? ActiveOpacity
			: IdleOpacity;

		AnimateOpacity(target);
	}

	private void AnimateOpacity(double target)
	{
		var animation = new DoubleAnimation
		{
			From = Opacity,
			To = target,
			Duration = TimeSpan.FromMilliseconds(150),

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
	}

	private void ToggleVisibility()
	{
		if (IsVisible)
			Hide();
		else
			Show();
	}

	private void Dispatch(Action action)
	{
		Dispatcher.BeginInvoke(
			DispatcherPriority.Background,
			action);
	}
}