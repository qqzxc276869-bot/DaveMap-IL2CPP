using BepInEx.Configuration;
using UnityEngine;

namespace DaveDiverMapOnly.Features;

public static class DiveMap
{
	public static ConfigEntry<bool> Enabled;

	public static ConfigEntry<KeyCode> ToggleKey;

	public static ConfigEntry<bool> ShowEscapePods;

	public static ConfigEntry<bool> ShowFish;

	public static ConfigEntry<bool> ShowAggressiveFish;

	public static ConfigEntry<bool> ShowCatchableFish;

	public static ConfigEntry<bool> ShowChests;

	public static ConfigEntry<float> MapSize;

	public static ConfigEntry<float> MapOpacity;

	public static ConfigEntry<float> MiniMapZoom;

	public static ConfigEntry<bool> MiniMapEnabled;

	public static ConfigEntry<MiniMapCorner> MiniMapPosition;

	public static ConfigEntry<float> MiniMapOffsetX;

	public static ConfigEntry<float> MiniMapOffsetY;

	public static ConfigEntry<bool> ShowOres;

	public static ConfigEntry<float> MarkerScale;

	public static ConfigEntry<bool> UseGameIcons;

	public static ConfigEntry<bool> UsePropIcons;

	public static ConfigEntry<float> PropIconSize;

	public static ConfigEntry<float> BigMapPropIconSize;

	public static ConfigEntry<float> GameIconSize;

	public static ConfigEntry<float> BigMapGameIconSize;

	public static ConfigEntry<bool> ShowDistantFish;

	public static ConfigEntry<bool> DiveMapDebugLog;

	public static bool IsDebug => DiveMapDebugLog.Value;

	public static void Init(ConfigFile config)
	{
		Enabled = config.Bind("DiveMap", "Enabled", defaultValue: true, "Enable the dive map HUD");
		ToggleKey = config.Bind("DiveMap", "ToggleKey", KeyCode.M, "Key to toggle the enlarged map view");
		MiniMapEnabled = config.Bind("DiveMap", "MiniMapEnabled", defaultValue: true, "Show the minimap overlay during diving");
		MiniMapPosition = config.Bind("DiveMap", "MiniMapPosition", MiniMapCorner.TopRight, "Screen corner for the minimap");
		MiniMapOffsetX = config.Bind("DiveMap", "MiniMapOffsetX", 16f, new ConfigDescription("Minimap horizontal offset from screen edge", new AcceptableValueRange<float>(0f, 500f)));
		MiniMapOffsetY = config.Bind("DiveMap", "MiniMapOffsetY", 16f, new ConfigDescription("Minimap vertical offset from screen edge", new AcceptableValueRange<float>(0f, 500f)));
		MapSize = config.Bind("DiveMap", "MapSize", 0.3f, new ConfigDescription("Minimap size as fraction of screen height", new AcceptableValueRange<float>(0.15f, 0.5f)));
		MiniMapZoom = config.Bind("DiveMap", "MiniMapZoom", 3f, new ConfigDescription("Minimap zoom level (higher = more zoomed in)", new AcceptableValueRange<float>(1f, 10f)));
		MapOpacity = config.Bind("DiveMap", "MapOpacity", 0.8f, new ConfigDescription("Minimap opacity", new AcceptableValueRange<float>(0.3f, 1f)));
		ShowEscapePods = config.Bind("DiveMap", "ShowEscapePods", defaultValue: true, "Show escape pod/mirror markers on the map");
		ShowOres = config.Bind("DiveMap", "ShowOres", defaultValue: true, "Show ore/mineral markers on the map");
		ShowFish = config.Bind("DiveMap", "ShowFish", defaultValue: true, "Show normal fish markers on the map (non-aggressive, non-catchable). Note: some large fish like tuna patrol fixed routes and can deal contact damage, but are classified as normal since they don't actively chase the player.");
		ShowAggressiveFish = config.Bind("DiveMap", "ShowAggressiveFish", defaultValue: true, "Show aggressive fish markers on the map. These fish actively attack or chase the player (e.g. sharks, jellyfish, lionfish, triggerfish).");
		ShowCatchableFish = config.Bind("DiveMap", "ShowCatchableFish", defaultValue: true, "Show catchable fish markers on the map. These fish flee from the player and can be caught with special tools (e.g. shrimp, seahorse).");
		ShowChests = config.Bind("DiveMap", "ShowChests", defaultValue: true, "Show chest markers on the map");
		MarkerScale = config.Bind("DiveMap", "MarkerScale", 1f, new ConfigDescription("Scale multiplier for all map markers", new AcceptableValueRange<float>(0.5f, 3f)));
		UsePropIcons = config.Bind("DiveMap", "UsePropIcons", defaultValue: true, "Use DaveMap icons for chest, weapon, oxygen, seasoning and escape markers.");
		PropIconSize = config.Bind("DiveMap", "PropIconSize", 20f, new ConfigDescription("Original prop icon size on the minimap, before MarkerScale", new AcceptableValueRange<float>(12f, 40f)));
		BigMapPropIconSize = config.Bind("DiveMap", "BigMapPropIconSize", 26f, new ConfigDescription("Original prop icon size on the enlarged map, before MarkerScale", new AcceptableValueRange<float>(16f, 64f)));
		UseGameIcons = config.Bind("DiveMap", "UseGameIcons", defaultValue: true, "Use original game inventory icons for fish and minerals when available; otherwise keep category markers.");
		GameIconSize = config.Bind("DiveMap", "GameIconSize", 18f, new ConfigDescription("Original icon size on the minimap, before MarkerScale", new AcceptableValueRange<float>(12f, 40f)));
		BigMapGameIconSize = config.Bind("DiveMap", "BigMapGameIconSize", 28f, new ConfigDescription("Original icon size on the enlarged map, before MarkerScale", new AcceptableValueRange<float>(16f, 64f)));
		ShowDistantFish = config.Bind("DiveMap", "ShowDistantFish", defaultValue: false, "Show markers for distant fish that are streamed out by the game (frozen at last known position)");
		DiveMapDebugLog = config.Bind("DiveMap", "DebugLog", defaultValue: false, "Enable verbose logging for the dive map");
		GameObject gameObject = new GameObject("DiveMapOnlyUpdater");
		Object.DontDestroyOnLoad(gameObject);
		gameObject.hideFlags = HideFlags.HideAndDontSave;
		Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<DiveMapBehaviour>();
		gameObject.AddComponent<DiveMapBehaviour>();
		Plugin.Log.LogInfo("DiveMap initialized (toggle big map: " + ToggleKey.Value.ToString() + ")");
	}
}
