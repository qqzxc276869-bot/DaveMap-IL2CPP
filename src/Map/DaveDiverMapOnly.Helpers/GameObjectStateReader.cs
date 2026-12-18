using System.Reflection;

namespace DaveDiverMapOnly.Helpers;

internal static class GameObjectStateReader
{
	private static class PlayerContract
	{
		internal static readonly PropertyInfo Scenario = typeof(PlayerCharacter).GetProperty("IsScenarioPlaying", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
	}

	private static class MiningContract
	{
		internal static readonly PropertyInfo Clear = typeof(InteractionGimmick_Mining).GetProperty("isClear", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
	}

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	internal static bool ScenarioPlaying(PlayerCharacter player)
	{
		object obj = PlayerContract.Scenario?.GetValue(player);
		bool flag = default;
		int num;
		if (obj is bool)
		{
			flag = (bool)obj;
			num = 1;
		}
		else
		{
			num = 0;
		}
		return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
	}

	internal static bool MiningCleared(InteractionGimmick_Mining node)
	{
		object obj = MiningContract.Clear?.GetValue(node);
		bool flag = default;
		int num;
		if (obj is bool)
		{
			flag = (bool)obj;
			num = 1;
		}
		else
		{
			num = 0;
		}
		return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
	}
}
