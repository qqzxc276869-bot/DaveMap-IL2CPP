using System.Reflection;
using DR.AI;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class FishOwnerReader
{
	private static readonly PropertyInfo OwnerField = typeof(FishInteractionBody).GetProperty("_ownerFish", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

	internal static SABaseFishSystem Get(FishInteractionBody fish)
	{
		object result;
		if (!((Object)fish == null))
		{
			object obj = OwnerField?.GetValue(fish);
			result = ((obj is SABaseFishSystem) ? obj : null);
		}
		else
		{
			result = null;
		}
		return (SABaseFishSystem)result;
	}
}
