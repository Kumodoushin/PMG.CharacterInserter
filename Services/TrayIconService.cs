using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace PMG.CharacterInserter.Services;

internal sealed class TrayIconService : IDisposable
{
	private readonly Forms.NotifyIcon _icon;
	private readonly Forms.ContextMenuStrip _menu;

	public event Action? ExitRequested;
	public event Action? ToggleVisibilityRequested;

	public TrayIconService()
	{
		_menu = new Forms.ContextMenuStrip();

		_menu.Items.Add(
			"Show / Hide",
			null,
			(_, _) => ToggleVisibilityRequested?.Invoke());

		_menu.Items.Add(new Forms.ToolStripSeparator());

		_menu.Items.Add(
			"Exit",
			null,
			(_, _) => ExitRequested?.Invoke());

		_icon = new Forms.NotifyIcon
		{
			Text = "Character Inserter",
			Icon = Drawing.SystemIcons.Application,
			ContextMenuStrip = _menu,
			Visible = true
		};

		_icon.DoubleClick += (_, _) =>
			ToggleVisibilityRequested?.Invoke();
	}

	public void Dispose()
	{
		_icon.Visible = false;
		_icon.Dispose();
		_menu.Dispose();
	}
}