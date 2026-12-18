using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using DaveDiverMapOnly.Helpers;
using HarmonyLib;
using UnityEngine;

namespace DaveDiverMapOnly.Features;

internal static class SpeedControl
{
	internal static ConfigEntry<bool> Enabled;

	internal static ConfigEntry<bool> ShowIndicator;

	internal static ConfigEntry<KeyCode> ToggleKey;

	internal static ConfigEntry<KeyCode> DecreaseKey;

	internal static ConfigEntry<KeyCode> IncreaseKey;

	internal static ConfigEntry<float> Multiplier;

	internal static SpeedControlBehaviour Instance;

	internal static void Init(ConfigFile config)
	{
		Enabled = config.Bind("SpeedControl", "Enabled", defaultValue: true, "Enable optional game-speed hotkeys. Each game launch starts at normal speed.");
		ToggleKey = config.Bind("SpeedControl", "ToggleKey", KeyCode.F6, "Toggle between normal speed and the chosen multiplier.");
		DecreaseKey = config.Bind("SpeedControl", "DecreaseKey", KeyCode.F7, "Decrease game speed: 3, 2, 1.5, 1, 0.5. Available in every scene.");
		IncreaseKey = config.Bind("SpeedControl", "IncreaseKey", KeyCode.F8, "Increase game speed: 0.5, 1, 1.5, 2, 3. Available in every scene.");
		Multiplier = config.Bind("SpeedControl", "Multiplier", 2f, new ConfigDescription("Remembered non-normal speed multiplier. 1 retains the previous alternate. F6 activation is never saved.", new AcceptableValueRange<float>(0.5f, 3f)));
		ShowIndicator = config.Bind("SpeedControl", "ShowIndicator", defaultValue: true, "Show a small speed indicator while accelerated/slowed and briefly after returning to normal.");
		InstallTimeHook();
		GameObject gameObject = new GameObject("DaveMapSpeedControl");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		gameObject.hideFlags = HideFlags.HideAndDontSave;
		Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<SpeedControlBehaviour>();
		gameObject.AddComponent<SpeedControlBehaviour>();
		ManualLogSource log = Plugin.Log;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(72, 3, out var isEnabled);
		if (isEnabled)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("SpeedControl ready (normal speed on startup; ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(ToggleKey.Value);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" toggle, ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(DecreaseKey.Value);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" slower, ");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(IncreaseKey.Value);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" faster).");
		}
		log.LogInfo(bepInExInfoLogInterpolatedStringHandler);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static void InstallTimeHook()
	{
		MethodInfo methodInfo = AccessTools.Method(typeof(TimeManager), "SetTimeScaleInternal", new Type[1] { typeof(float) });
		if (methodInfo == null || methodInfo.IsStatic || methodInfo.ReturnType != typeof(void))
		{
			throw new MissingMethodException("TimeManager.SetTimeScaleInternal(float)");
		}
		new Harmony("com.davediver.maponly.speed").Patch(methodInfo, null, new HarmonyMethod(typeof(SpeedControl), "GameTimeWritten"));
	}

	private static void GameTimeWritten()
	{
		if (!Compatibility.Speed.Available)
		{
			return;
		}
		try
		{
			Instance?.GameTimeWritten();
		}
		catch (Exception error)
		{
			Compatibility.Speed.Report(error, Time.unscaledTime);
			try
			{
				Instance?.StopAfterFailure();
			}
			catch
			{
			}
		}
	}
}
