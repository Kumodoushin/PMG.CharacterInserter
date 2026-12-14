namespace PMG.CharacterInserter.Models;

internal sealed class ApplicationSettings
{
	public double? WidgetLeft { get; set; }
	public double? WidgetTop { get; set; }

	public double IdleOpacity { get; set; } = 0.4;
	public double ActiveOpacity { get; set; } = 1.0;

	public int AnimationDurationMs { get; set; } = 150;

	public bool WidgetVisible { get; set; } = true;
}