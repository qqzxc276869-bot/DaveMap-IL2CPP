using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Common;
using DR;
using DR.AI;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class EntranceDestinations
{
	private static class Fields
	{
		internal static readonly PropertyInfo EnterType = Require<SceneEnterTrigger, SceneType>("sceneType");

		internal static readonly PropertyInfo EventId = Require<SceneEnterTrigger, int>("m_EventSceneID");

		internal static readonly PropertyInfo EnterBoss = Require<SceneEnterTrigger, EnumBossFishType>("m_BossType");

		internal static readonly PropertyInfo EnterReturn = Require<SceneEnterTrigger, SceneConnectLocationID>("ToStartPointID");

		internal static readonly PropertyInfo ExitReturn = Require<SceneExitTrigger, SceneConnectLocationID>("ToStartPointID");

		internal static readonly PropertyInfo TaskReturn = Require<SceneExitTriggerTaskClear, SceneConnectLocationID>("ToStartPointID");
	}

	private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	internal const string Unknown = "Destination unavailable";

	internal const string DestinationFormat = "To: {0}";

	private static PropertyInfo Require<TTrigger, TField>(string name)
	{
		Type typeFromHandle = typeof(TTrigger);
		PropertyInfo field = typeFromHandle.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field?.PropertyType != typeof(TField))
		{
			throw new MissingFieldException(typeFromHandle.FullName, name);
		}
		return field;
	}

	internal static string Describe(MonoBehaviour trigger)
	{
		if (trigger == null || !Compatibility.EntranceDestinations.Available)
		{
			return I18n.T("Destination unavailable");
		}
		try
		{
			string text = Resolve(trigger);
			return string.IsNullOrWhiteSpace(text) ? I18n.T("Destination unavailable") : string.Format(I18n.T("To: {0}"), text);
		}
		catch (Exception error)
		{
			Compatibility.EntranceDestinations.Report(error, Time.unscaledTime);
			return I18n.T("Destination unavailable");
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static string Resolve(MonoBehaviour trigger)
	{

		DataManager val = GameInstances.Existing<DataManager>();
		BossSceneEntryTrigger val2 = (BossSceneEntryTrigger)(object)((trigger is BossSceneEntryTrigger) ? trigger : null);
		if (val2 != null)
		{
			return BossName(val, val2.enterBossType);
		}
		SceneExitTriggerTaskClear val3 = (SceneExitTriggerTaskClear)(object)((trigger is SceneExitTriggerTaskClear) ? trigger : null);
		if (val3 != null)
		{
			return ReturnName(val, (SceneConnectLocationID)Fields.TaskReturn.GetValue(val3));
		}
		SceneExitTrigger val4 = (SceneExitTrigger)(object)((trigger is SceneExitTrigger) ? trigger : null);
		if (val4 != null)
		{
			return ReturnName(val, (SceneConnectLocationID)Fields.ExitReturn.GetValue(val4));
		}
		SceneEnterTrigger val5 = (SceneEnterTrigger)(object)((trigger is SceneEnterTrigger) ? trigger : null);
		if (val5 == null)
		{
			return null;
		}
		SceneType val6 = (SceneType)Fields.EnterType.GetValue(val5);
		SceneType val7 = val6;
		switch ((int)val7 - 2)
		{
		case 0:
			return I18n.T("Surface boat");
		case 1:
		case 2:
			return ReturnName(val, (SceneConnectLocationID)Fields.EnterReturn.GetValue(val5));
		case 6:
			return BossName(val, (EnumBossFishType)Fields.EnterBoss.GetValue(val5));
		default:
		{
			int num = (int)Fields.EventId.GetValue(val5);
			return (num > 0 && (UnityEngine.Object)val != null) ? SceneLabel(val, val.GetScene(num)) : null;
		}
		}
	}

	private static string SceneLabel(DataManager data, GameScene scene)
	{
		if (scene == null)
		{
			return null;
		}
		string worldTextID = scene.WorldTextID;
		if (data.TextDataDic != null && !string.IsNullOrWhiteSpace(worldTextID) && data.TextDataDic.ContainsKey(worldTextID))
		{
			string text = data.GetText(worldTextID)?.Trim();
			if (!string.IsNullOrEmpty(text) && text != worldTextID)
			{
				return text;
			}
		}
		return KnownSceneLabel(scene.SceneName);
	}

	private static string BossName(DataManager data, EnumBossFishType boss)
	{

		string text = ((int)boss - 1) switch
		{
			0 => "Boss_000",
			1 => "Boss_001",
			2 => "Boss_002",
			6 => "Boss_006_MantisShrimp",
			9 => "Boss_008_Great_White_Shark",
			8 => "Boss_009_Helicoprion",
			10 => "Boss_010_Anomalocaris",
			11 => "Boss_011_Lusca",
			_ => null,
		};
		if (text == null)
		{
			return I18n.T("Boss arena");
		}
		return (((UnityEngine.Object)data != null) ? SceneLabel(data, data.GetScene(text)) : null) ?? KnownSceneLabel(text) ?? I18n.T("Boss arena");
	}

	private static string ReturnName(DataManager data, SceneConnectLocationID location)
	{
		string text = ((object)location/*cast due to constrained. prefix*/).ToString();
		if (text.StartsWith("Level_", StringComparison.Ordinal) && text.Length > 8 && text[7] == '_')
		{
			char c = text[6];
			if (c == 'A' || c == 'B' || c == 'C')
			{
				SceneContext s_Instance = SingletonNoMono<SceneContext>.s_Instance;
				SceneMapLayerDataCache val = ((s_Instance != null) ? s_Instance.GetSceneDataCacheByLayer(c) : null);
				string text2 = ((val != null && (UnityEngine.Object)data != null) ? SceneLabel(data, data.GetScene(((SceneMapLayerData)val).SceneID)) : null);
				if (!string.IsNullOrEmpty(text2))
				{
					return text2;
				}
				return I18n.T(c switch
				{
					'B' => "Blue Hole Medium Depth",
					'A' => "Blue Hole Shallows",
					_ => "Blue Hole Depths",
				});
			}
		}
		if (text.StartsWith("GlacialArea_Main01", StringComparison.Ordinal))
		{
			return I18n.T("Glacial Area");
		}
		return I18n.T("Previous dive area");
	}

	private static string KnownSceneLabel(string sceneName)
	{
		string text;
		switch (sceneName)
		{
		case "MermanVillage":
			text = "Sea People Village";
			break;
		case "MermanVillage_Recordroom":
			text = "Sea People Record Chamber";
			break;
		case "MermanWarehouse":
			text = "Sea People Warehouse";
			break;
		case "GlacialPassage_Lobby":
		case "GlacialPassage_EndLobby":
			text = "Glacial Passage";
			break;
		case "GlacialPassage_Area01":
			text = "Glacial Passage, room 1";
			break;
		case "GlacialPassage_Area02":
			text = "Glacial Passage, room 2";
			break;
		case "GlacialPassage_Area03":
		case "GlacialPassage_Area03_AfterMission":
			text = "Glacial Passage, room 3";
			break;
		case "GlacialArea_Main_01":
			text = "Glacial Area";
			break;
		case "GlacialArea_Dungeon_01":
			text = "Glacial Area, cave 1";
			break;
		case "GlacialArea_Dungeon_02":
			text = "Glacial Area, cave 2";
			break;
		case "GlacialArea_Dungeon_03":
		case "GlacialArea_Dungeon_03_AfterMission":
			text = "Glacial Area, cave 3";
			break;
		case "ControlCenter_Puzzle":
		case "ControlCenter_Passage":
		case "ControlCenter_LaserWave":
		case "ControlCenter_BossChasing":
			text = "Control Room";
			break;
		case "SecretRoom_BabyWhale":
			text = "Baby whale cave";
			break;
		case "SecretRoom_HerbManHouse":
			text = "Herbalist's house";
			break;
		case "SecretRoom_Octopus01_L":
		case "SecretRoom_Octopus01_R":
			text = "Octopus hideout";
			break;
		case "SecretRoom_UnderwaterLake":
			text = "Underwater Lake";
			break;
		case "Boss_000":
			text = "Giant squid arena";
			break;
		case "Boss_001":
			text = "Hermit crab arena";
			break;
		case "Boss_002":
			text = "Wolffish arena";
			break;
		case "Boss_006_MantisShrimp":
			text = "Mantis shrimp arena";
			break;
		case "Boss_008_Great_White_Shark":
			text = "Great white shark arena";
			break;
		case "Boss_009_Helicoprion":
			text = "Helicoprion arena";
			break;
		case "Boss_010_Anomalocaris":
			text = "Anomalocaris arena";
			break;
		case "Boss_011_Lusca":
			text = "Lusca arena";
			break;
		default:
			text = null;
			break;
		}
		string text2 = text;
		return (text2 == null) ? null : I18n.T(text2);
	}
}
