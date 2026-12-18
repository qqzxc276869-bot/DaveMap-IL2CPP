using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DaveDiverMapOnly.Helpers;

internal sealed class DistantFishDiscovery
{
	internal const float Interval = 5f;

	private float _nextScan = float.NegativeInfinity;

	internal int Refresh(HashSet<FishInteractionBody> registry, bool enabled, float now)
	{
		if (!enabled)
		{
			Reset();
			return 0;
		}
		if (now < _nextScan)
		{
			return 0;
		}
		_nextScan = now + 5f;
		int num = 0;
		FishInteractionBody[] array = Object.FindObjectsByType<FishInteractionBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
		foreach (FishInteractionBody val in array)
		{
			try
			{
				if (!((Object)val == null))
				{
					Scene scene = ((Component)val).gameObject.scene;
					if (scene.IsValid() && scene.isLoaded && !(scene.name == "DontDestroyOnLoad") && registry.Add(val))
					{
						num++;
					}
				}
			}
			catch
			{
			}
		}
		return num;
	}

	internal void Reset()
	{
		_nextScan = float.NegativeInfinity;
	}
}
