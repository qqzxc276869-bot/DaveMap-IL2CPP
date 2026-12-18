using System;
using System.Collections.Generic;
using DR;
using DR.AI;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal sealed class GameIconProvider
{
	private sealed class CachedIcon
	{
		public Sprite Sprite;

		public float RetryAt;
	}

	private readonly Dictionary<string, CachedIcon> _icons = new Dictionary<string, CachedIcon>(StringComparer.Ordinal);

	private int _frame = -1;

	private int _loads;

	private const int LoadsPerFrame = 8;

	internal Sprite ForLegend(string key)
	{
		return Resolve(key);
	}

	internal Sprite ForFish(FishInteractionBody fish)
	{
		try
		{
			SABaseFishSystem val = FishOwnerReader.Get(fish);
			if ((UnityEngine.Object)val != null && ((FishAISystem)val).FishInfo != null)
			{
				return Resolve(((FishAISystem)val).FishInfo.ItemIcon);
			}
			FishAISystem val2 = ((Component)fish).GetComponentInParent<FishAISystem>();
			if ((UnityEngine.Object)val2 == null)
			{
				val2 = ((Component)fish).GetComponentInChildren<FishAISystem>(true);
			}
			if ((UnityEngine.Object)val2 != null && val2.FishInfo != null)
			{
				return Resolve(val2.FishInfo.ItemIcon);
			}
			CarvingLootBody val3 = ((Component)fish).GetComponentInParent<CarvingLootBody>();
			if ((UnityEngine.Object)val3 == null)
			{
				val3 = ((Component)fish).GetComponentInChildren<CarvingLootBody>(true);
			}
			return ((UnityEngine.Object)val3 != null && val3.FishInfo != null) ? Resolve(val3.FishInfo.ItemIcon) : null;
		}
		catch
		{
			return null;
		}
	}

	internal Sprite ForOre(BreakableLootObject ore)
	{
		try
		{
			return ForDrops(ore.ItemSpawner);
		}
		catch
		{
			return null;
		}
	}

	internal Sprite ForMiningNode(InteractionGimmick_Mining node)
	{
		try
		{
			InstanceItemSpawnHandler val = ((Component)node).GetComponent<InstanceItemSpawnHandler>();
			if ((UnityEngine.Object)val == null)
			{
				val = ((Component)node).GetComponentInChildren<InstanceItemSpawnHandler>(true);
			}
			return ((UnityEngine.Object)val == null) ? null : ForItemIds(val.GetSpawnItemIDList());
		}
		catch
		{
			return null;
		}
	}

	private Sprite ForDrops(ISpawnObjectHandler spawner)
	{
		return (spawner == null) ? null : ForItemIds(spawner.GetSpawnItemIDList());
	}

	private Sprite ForItemIds(Il2CppSystem.Collections.Generic.List<int> ids)
	{
		DataManager val = GameInstances.Existing<DataManager>();
		if ((UnityEngine.Object)val == null || ids == null || ids.Count == 0 || ids.Count > 64)
		{
			return null;
		}
		string text = null;
		for (int i = 0; i < ids.Count; i++)
		{
			Items items = val.GetItems(ids[i]);
			if (items == null)
			{
				return null;
			}
			string text2 = (string.IsNullOrWhiteSpace(items.ItemUIIcon) ? items.ItemIcon : items.ItemUIIcon);
			if (string.IsNullOrWhiteSpace(text2))
			{
				return null;
			}
			if (text != null && !string.Equals(text, text2, StringComparison.Ordinal))
			{
				return null;
			}
			text = text2;
		}
		return Resolve(text);
	}

	private Sprite Resolve(string key)
	{
		if (string.IsNullOrWhiteSpace(key))
		{
			return null;
		}
		float unscaledTime = Time.unscaledTime;
		if (_icons.TryGetValue(key, out var value))
		{
			if (value.Sprite != null)
			{
				return value.Sprite;
			}
			if (unscaledTime < value.RetryAt)
			{
				return null;
			}
		}
		if (_frame != Time.frameCount)
		{
			_frame = Time.frameCount;
			_loads = 0;
		}
		if (_loads >= 8 || !SingletonNoMono<SpriteCollection>.hasInstance)
		{
			return null;
		}
		_loads++;
		Sprite sprite = null;
		try
		{
			sprite = SingletonNoMono<SpriteCollection>.Instance.GetSprite(key);
		}
		catch (Exception ex)
		{
			Plugin.Debug("[MapIcons] " + key + ": " + ex.Message);
		}
		if (_icons.Count >= 1024)
		{
			_icons.Clear();
		}
		_icons[key] = new CachedIcon
		{
			Sprite = sprite,
			RetryAt = unscaledTime + 10f
		};
		if (sprite != null)
		{
			Plugin.Debug("[MapIcons] loaded " + key);
		}
		return sprite;
	}

	internal void Clear()
	{
		_icons.Clear();
		_frame = -1;
		_loads = 0;
	}
}
