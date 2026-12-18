using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using DaveDiverMapOnly.Features;
using DaveDiverMapOnly.Helpers;

namespace DaveDiverMapOnly;

[BepInPlugin("com.davediver.maponly", "DaveMap IL2CPP", "1.4.3.1")]
public sealed class Plugin : BasePlugin
{
	public const string Id = "com.davediver.maponly";

	internal new static ManualLogSource Log;

	internal static void Debug(string message)
	{
		if (DiveMap.IsDebug)
		{
			Log.LogInfo(message);
		}
	}

	public override void Load()
	{
		Log = base.Log;
		Log.LogInfo("DaveMapOnly 1.4.3.1 IL2CPP port for 1.0.6.2132.");
		I18n.LanguageSetting = Config.Bind("DiveMap", "Language", ModLanguage.Chinese, "Map legend and controls language. Auto uses the game language when available.");
		Compatibility.Map.Start(() =>
		{
			DiveMap.Init(Config);
			EntityRegistry.Install();
		});
		Compatibility.Speed.Start(() =>
		{
			SpeedControl.Init(Config);
		});
	}
}
