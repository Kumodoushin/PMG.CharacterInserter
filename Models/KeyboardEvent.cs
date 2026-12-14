namespace PMG.CharacterInserter.Models;

internal sealed class KeyboardEvent
{
	public required uint VirtualKey { get; init; }
	public required uint ScanCode { get; init; }
	public required bool IsKeyDown { get; init; }
	public required bool IsInjected { get; init; }

	public bool Handled { get; set; }
}