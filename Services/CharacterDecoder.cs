using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using PMG.CharacterInserter.Models;

namespace PMG.CharacterInserter.Services;

internal sealed class CharacterDecoder
{
	static CharacterDecoder()
	{
		Encoding.RegisterProvider(
			CodePagesEncodingProvider.Instance);
	}
	public bool TryDecode(
	string code,
	CharacterCodeMode mode,
	out string character)
	{
		character = string.Empty;

		if (string.IsNullOrWhiteSpace(code))
			return false;

		switch (mode)
		{
			case CharacterCodeMode.AltCode:

				if (!byte.TryParse(
					code,
					NumberStyles.None,
					CultureInfo.InvariantCulture,
					out var altValue))
				{
					return false;
				}

				var codePage = code.StartsWith('0')
					? GetACP()
					: GetOEMCP();

				character = Encoding
					.GetEncoding((int)codePage)
					.GetString([altValue]);

				return !string.IsNullOrEmpty(character) && !character.Any(char.IsControl);

			case CharacterCodeMode.UnicodeDecimal:
			case CharacterCodeMode.UnicodeHexadecimal:

				var style = mode == CharacterCodeMode.UnicodeHexadecimal
					? NumberStyles.HexNumber
					: NumberStyles.None;

				if (!int.TryParse(
					code,
					style,
					CultureInfo.InvariantCulture,
					out var unicodeValue))
				{
					return false;
				}

				if (!Rune.IsValid(unicodeValue))
					return false;

				character = char.ConvertFromUtf32(unicodeValue);

				return true;

			default:
				return false;
		}
	}
	public string Decode(string code, CharacterCodeMode mode)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(code);

		return mode switch
		{
			CharacterCodeMode.AltCode =>
				DecodeAltCode(code),

			CharacterCodeMode.UnicodeDecimal =>
				DecodeUnicode(code, NumberStyles.None),

			CharacterCodeMode.UnicodeHexadecimal =>
				DecodeUnicode(code, NumberStyles.HexNumber),

			_ => throw new ArgumentOutOfRangeException(nameof(mode))
		};
	}

	private static string DecodeAltCode(string code)
	{
		var value = byte.Parse(
			code,
			NumberStyles.None,
			CultureInfo.InvariantCulture);

		var codePage = code.StartsWith('0')
			? GetACP()
			: GetOEMCP();

		var encoding = Encoding.GetEncoding((int)codePage);

		return encoding.GetString([value]);
	}

	private static string DecodeUnicode(
		string code,
		NumberStyles numberStyles)
	{
		var value = int.Parse(
			code,
			numberStyles,
			CultureInfo.InvariantCulture);

		return char.ConvertFromUtf32(value);
	}

	[DllImport("kernel32.dll")]
	private static extern uint GetACP();

	[DllImport("kernel32.dll")]
	private static extern uint GetOEMCP();
}