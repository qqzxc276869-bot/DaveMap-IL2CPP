using DR.AI;
using UniRx;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class FishMarkerVisibility
{
	internal static bool ShouldShow(FishInteractionBody fish, bool showDistant)
	{
		try
		{
			if ((Object)fish == null)
			{
				return false;
			}
			bool activeInHierarchy = ((Component)fish).gameObject.activeInHierarchy;
			if (activeInHierarchy)
			{
				return true;
			}
			if (!showDistant)
			{
				return false;
			}
			SABaseFishSystem val = FishOwnerReader.Get(fish);
			if ((Object)val == null)
			{
				val = ((Component)fish).GetComponentInParent<SABaseFishSystem>();
			}
			FishAISystem val2 = (FishAISystem)(object)val;
			if ((Object)val2 == null)
			{
				val2 = ((Component)fish).GetComponentInParent<FishAISystem>();
			}
			bool flag = (Object)val2 != null;
			bool removed = false;
			if (flag)
			{
				removed = val2.IsCorpse || val2.IsFishCaptured;
				ReactiveProperty<bool> val3 = (((Object)val != null) ? val.IsDeadRP : null);
				if (val3 != null && val3.Value)
				{
					removed = true;
				}
			}
			bool activeSelf = ((Component)fish).gameObject.activeSelf;
			Transform parent = ((Component)fish).transform.parent;
			bool parentActive = parent != null && parent.gameObject.activeInHierarchy;
			return Decide(showDistant, activeInHierarchy, flag, removed, activeSelf, parentActive, fish.IsEnableInteraction);
		}
		catch
		{
			return false;
		}
	}

	internal static bool Decide(bool showDistant, bool active, bool hasOwner, bool removed, bool selfActive, bool parentActive, bool interactionEnabled)
	{
		if (active)
		{
			return true;
		}
		if (!showDistant | removed)
		{
			return false;
		}
		if (hasOwner)
		{
			return true;
		}
		if (selfActive)
		{
			return true;
		}
		return !parentActive & interactionEnabled;
	}
}
