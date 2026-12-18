using System;

namespace DaveDiverMapOnly.Helpers;

internal static class PropIconClassifier
{
	internal static PropIconKind ChestKind(string name, bool isWeapon)
	{
		if (name == null)
		{
			name = string.Empty;
		}
		if (Has(name, "O2") || Has(name, "Oxygen") || Has(name, "ShellFish004"))
		{
			return PropIconKind.Oxygen;
		}
		if (Has(name, "IngredientPot"))
		{
			return PropIconKind.Seasoning;
		}
		if (isWeapon || Has(name, "Weapon"))
		{
			return PropIconKind.Weapon;
		}
		return PropIconKind.Chest;
	}

	internal static string ResourceName(PropIconKind kind)
	{
		return "MapIcons." + kind.ToString().ToLowerInvariant() + ".png";
	}

	private static bool Has(string value, string part)
	{
		return value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
	}
}
