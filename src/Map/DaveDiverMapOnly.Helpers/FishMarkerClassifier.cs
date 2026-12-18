using DR.AI;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class FishMarkerClassifier
{
	internal static bool UsesCatchNet(FishInteractionBody fish, bool legacyCatchable)
	{

		try
		{
			SABaseFishSystem val = FishOwnerReader.Get(fish);
			if ((Object)val == null)
			{
				val = ((Component)fish).GetComponentInParent<SABaseFishSystem>();
			}
			if ((Object)val == null)
			{
				val = ((Component)fish).GetComponentInChildren<SABaseFishSystem>(true);
			}
			SACatchableData val2 = ((val != null) ? val.GetAIData<SACatchableData>() : null);
			if (val2 != null)
			{
				return (int)val2.conditionType == 2 && (int)val2.unlockedContent == 10030;
			}
		}
		catch
		{
		}
		return legacyCatchable;
	}
}
