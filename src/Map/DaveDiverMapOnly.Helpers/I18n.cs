using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using DR.Save;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

public static class I18n
{
	private static readonly Dictionary<string, string> ZhCn = new Dictionary<string, string>
	{
		["Player"] = "玩家",
		["Escape Point"] = "逃生点",
		["Region Entrance"] = "区域入口",
		["To: {0}"] = "前往：{0}",
		["Destination unavailable"] = "目的地未知",
		["Surface boat"] = "水面快艇",
		["Previous dive area"] = "返回潜水区域",
		["Boss arena"] = "首领区域",
		["Blue Hole Shallows"] = "蓝洞浅海",
		["Blue Hole Medium Depth"] = "蓝洞中层",
		["Blue Hole Depths"] = "蓝洞深海",
		["Sea People Village"] = "鲛人村",
		["Sea People Record Chamber"] = "鲛人族档案室",
		["Sea People Warehouse"] = "鲛人族仓库",
		["Glacial Passage"] = "冰河通道",
		["Glacial Passage, room 1"] = "冰河通道一区",
		["Glacial Passage, room 2"] = "冰河通道二区",
		["Glacial Passage, room 3"] = "冰河通道三区",
		["Glacial Area"] = "冰河区域",
		["Glacial Area, cave 1"] = "冰河区域一号洞窟",
		["Glacial Area, cave 2"] = "冰河区域二号洞窟",
		["Glacial Area, cave 3"] = "冰河区域三号洞窟",
		["Control Room"] = "控制室",
		["Baby whale cave"] = "小鲸鱼洞穴",
		["Herbalist's house"] = "药草商的家",
		["Octopus hideout"] = "章鱼藏身处",
		["Underwater Lake"] = "海底湖",
		["Giant squid arena"] = "巨型鱿鱼区域",
		["Hermit crab arena"] = "寄居蟹区域",
		["Wolffish arena"] = "狼鱼区域",
		["Mantis shrimp arena"] = "螳螂虾区域",
		["Great white shark arena"] = "大白鲨区域",
		["Helicoprion arena"] = "旋齿鲨区域",
		["Anomalocaris arena"] = "奇虾区域",
		["Lusca arena"] = "卢斯卡区域",
		["Aggressive Fish"] = "攻击性鱼",
		["Normal Fish"] = "普通鱼",
		["Catchable Fish"] = "可捕捉鱼",
		["Catch-net creatures"] = "捕虫网生物",
		["Chest"] = "宝箱",
		["Weapon Chest"] = "武器箱",
		["Seasoning Pot"] = "调料罐",
		["O2 Chest"] = "氧气箱",
		["Material Chest"] = "材料箱",
		["Ore"] = "矿石",
		["Scroll to Zoom"] = "滚轮缩放",
		["Middle-drag to Pan"] = "按住中键拖动",
		["Close"] = "关闭",
		["Mouse wheel"] = "滚轮",
		["Hold MMB"] = "按住中键",
		["Zoom map"] = "缩放地图",
		["Drag map"] = "拖动地图",
		["Close map"] = "关闭地图"
	};

	public static ConfigEntry<ModLanguage> LanguageSetting;

	private static bool _langDebugDone;

	public static bool IsChinese()
	{

		ConfigEntry<ModLanguage> languageSetting = LanguageSetting;
		if (languageSetting != null && languageSetting.Value == ModLanguage.Chinese)
		{
			return true;
		}
		ConfigEntry<ModLanguage> languageSetting2 = LanguageSetting;
		if (languageSetting2 != null && languageSetting2.Value == ModLanguage.English)
		{
			return false;
		}
		try
		{
			SaveSystem val = GameInstances.Existing<SaveSystem>();
			if ((Object)val != null)
			{
				SaveSystemUserOptionManager userOptionManager = val.UserOptionManager;
				if ((Object)userOptionManager != null)
				{
					Languages currentLanguage = userOptionManager.CurrentLanguage;
					bool flag = (int)currentLanguage == 6 || (int)currentLanguage == 41;
					LogAutoDetection("SaveSystem", $"CurrentLanguage={currentLanguage}({(int)currentLanguage})", flag);
					return flag;
				}
			}
		}
		catch
		{
		}
		SystemLanguage systemLanguage = Application.systemLanguage;
		bool flag2 = systemLanguage == SystemLanguage.Chinese || systemLanguage == SystemLanguage.ChineseSimplified || systemLanguage == SystemLanguage.ChineseTraditional;
		LogAutoDetection("OS", $"systemLanguage={systemLanguage}({(int)systemLanguage})", flag2);
		return flag2;
	}

	private static void LogAutoDetection(string source, string detail, bool isChinese)
	{
		if (_langDebugDone)
		{
			return;
		}
		try
		{
			ManualLogSource log = Plugin.Log;
			BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(38, 3, out var isEnabled);
			if (isEnabled)
			{
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral("[I18n] Auto detect via ");
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted(source);
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral(": ");
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted(detail);
				bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" → isChinese=");
				bepInExInfoLogInterpolatedStringHandler.AppendFormatted(isChinese);
			}
			log.LogInfo(bepInExInfoLogInterpolatedStringHandler);
			_langDebugDone = true;
		}
		catch
		{
		}
	}

	public static string T(string key)
	{
		if (IsChinese() && ZhCn.TryGetValue(key, out var value))
		{
			return value;
		}
		return key;
	}
}
