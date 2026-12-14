namespace PMG.CharacterInserter.Models;

internal sealed record CharacterCaptureState(
	string Code,
	CharacterCodeMode Mode,
	string? Character)
{
	public bool IsValid => Character is not null;
}