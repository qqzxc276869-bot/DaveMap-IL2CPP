using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class EntityRegistry
{
	private sealed class Hook
	{
		internal MethodInfo Target { get; }

		internal MethodInfo Callback { get; }

		internal Hook(Type gameType, string methodName, Delegate callback, params Type[] parameters)
		{
			Target = AccessTools.DeclaredMethod(gameType, methodName, parameters);
			if (Target == null || Target.IsStatic || Target.ReturnType != typeof(void))
			{
				throw new MissingMethodException(gameType.FullName, methodName + "(" + string.Join(", ", Array.ConvertAll(parameters, (Type p) => p.FullName)) + ")");
			}
			Callback = callback.Method;
		}
	}

	private const float PurgeInterval = 2f;

	private static float _purgeTimer;

	internal static void Install()
	{
		InstallGroup(Compatibility.Chests, "chests", ChestHooks);
		InstallGroup(Compatibility.Fish, "fish", FishHooks);
		InstallGroup(Compatibility.Ores, "ores", OreHooks);
		InstallGroup(Compatibility.Mining, "mining", MiningHooks);
		InstallGroup(Compatibility.Purge, "purge", PurgeHooks);
	}

	private static void InstallGroup(FeatureCompatibility feature, string name, Func<Hook[]> resolve)
	{
		feature.Start(() =>
		{
			Hook[] array = resolve();
			Harmony harmony = new Harmony("com.davediver.maponly.registry." + name);
			try
			{
				Hook[] array2 = array;
				foreach (Hook hook in array2)
				{
					harmony.Patch(hook.Target, null, new HarmonyMethod(hook.Callback));
				}
			}
			catch
			{
				try
				{
					harmony.UnpatchSelf();
				}
				catch (Exception t)
				{
					ManualLogSource log = Plugin.Log;
					BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(34, 2, out var isEnabled);
					if (isEnabled)
					{
						bepInExErrorLogInterpolatedStringHandler.AppendLiteral("[Compatibility/");
						bepInExErrorLogInterpolatedStringHandler.AppendFormatted(feature.Name);
						bepInExErrorLogInterpolatedStringHandler.AppendLiteral("] Rollback failed: ");
						bepInExErrorLogInterpolatedStringHandler.AppendFormatted(t);
					}
					log.LogError(bepInExErrorLogInterpolatedStringHandler);
				}
				throw;
			}
		});
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hook[] ChestHooks()
	{
		return new Hook[2]
		{
			new Hook(typeof(InstanceItemChest), "OnEnable", new Action<InstanceItemChest>(ChestEnabled)),
			new Hook(typeof(InstanceItemChest), "SuccessInteract", new Action<InstanceItemChest>(ChestInteracted), typeof(BaseCharacter))
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hook[] FishHooks()
	{
		return new Hook[1]
		{
			new Hook(typeof(FishInteractionBody), "Awake", new Action<FishInteractionBody>(FishAwake))
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hook[] OreHooks()
	{
		return new Hook[2]
		{
			new Hook(typeof(BreakableLootObject), "OnEnable", new Action<BreakableLootObject>(OreEnabled)),
			new Hook(typeof(BreakableLootObject), "OnDie", new Action<BreakableLootObject>(OreDied))
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hook[] MiningHooks()
	{
		return new Hook[1]
		{
			new Hook(typeof(InteractionGimmick_Mining), "Awake", new Action<InteractionGimmick_Mining>(MiningAwake))
		};
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Hook[] PurgeHooks()
	{
		return new Hook[1]
		{
			new Hook(typeof(PlayerCharacter), "Update", new Action(Purge))
		};
	}

	private static void ChestEnabled(InstanceItemChest __instance)
	{
		if (!Compatibility.Chests.Available)
		{
			return;
		}
		try
		{
			TrackedEntities<InstanceItemChest>.All.Add(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Chests.Report(error, Time.unscaledTime);
		}
	}

	private static void ChestInteracted(InstanceItemChest __instance)
	{
		if (!Compatibility.Chests.Available)
		{
			return;
		}
		try
		{
			TrackedEntities<InstanceItemChest>.All.Remove(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Chests.Report(error, Time.unscaledTime);
		}
	}

	private static void FishAwake(FishInteractionBody __instance)
	{
		if (!Compatibility.Fish.Available)
		{
			return;
		}
		try
		{
			TrackedEntities<FishInteractionBody>.All.Add(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Fish.Report(error, Time.unscaledTime);
		}
	}

	private static void OreEnabled(BreakableLootObject __instance)
	{
		if (!Compatibility.Ores.Available)
		{
			return;
		}
		try
		{
			RegisterOre(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Ores.Report(error, Time.unscaledTime);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void RegisterOre(BreakableLootObject ore)
	{

		if (!((UnityEngine.Object)ore == null))
		{
			var lootObjectType = ore.lootObjectType;
			if ((int)lootObjectType != 6 && (int)lootObjectType != 7)
			{
				TrackedEntities<BreakableLootObject>.All.Add(ore);
			}
		}
	}

	private static void OreDied(BreakableLootObject __instance)
	{
		if (!Compatibility.Ores.Available)
		{
			return;
		}
		try
		{
			TrackedEntities<BreakableLootObject>.All.Remove(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Ores.Report(error, Time.unscaledTime);
		}
	}

	private static void MiningAwake(InteractionGimmick_Mining __instance)
	{
		if (!Compatibility.Mining.Available)
		{
			return;
		}
		try
		{
			TrackedEntities<InteractionGimmick_Mining>.All.Add(__instance);
		}
		catch (Exception error)
		{
			Compatibility.Mining.Report(error, Time.unscaledTime);
		}
	}

	private static void Purge()
	{
		if (!Compatibility.Purge.Available)
		{
			return;
		}
		_purgeTimer += Time.unscaledDeltaTime;
		if (!(_purgeTimer < 2f))
		{
			_purgeTimer = 0f;
			if (Compatibility.Chests.Available)
			{
				PurgeCategory(Compatibility.Chests, PurgeChests);
			}
			if (Compatibility.Fish.Available)
			{
				PurgeCategory(Compatibility.Fish, PurgeFish);
			}
			if (Compatibility.Ores.Available)
			{
				PurgeCategory(Compatibility.Ores, PurgeOres);
			}
			if (Compatibility.Mining.Available)
			{
				PurgeCategory(Compatibility.Mining, PurgeMining);
			}
		}
	}

	private static void PurgeCategory(FeatureCompatibility feature, Action purge)
	{
		try
		{
			purge();
		}
		catch (Exception error)
		{
			feature.Report(error, Time.unscaledTime);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void PurgeChests()
	{
		TrackedEntities<InstanceItemChest>.Purge();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void PurgeFish()
	{
		TrackedEntities<FishInteractionBody>.Purge();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void PurgeOres()
	{
		TrackedEntities<BreakableLootObject>.Purge();
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void PurgeMining()
	{
		TrackedEntities<InteractionGimmick_Mining>.Purge();
	}
}
