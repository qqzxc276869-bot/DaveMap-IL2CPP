using System.Globalization;
using DaveDiverMapOnly.Features;
using UnityEngine;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Helpers;

internal sealed class SpeedIndicator
{
	private readonly GameObject _canvasGO;

	private readonly RectTransform _canvasRect;

	private readonly RectTransform _panelRect;

	private readonly Text _text;

	private readonly PixelMapFrame _frame;

	private bool _visible;

	internal SpeedIndicator()
	{
		_canvasGO = new GameObject("SpeedIndicatorCanvas");
		Object.DontDestroyOnLoad(_canvasGO);
		try
		{
			Canvas canvas = _canvasGO.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 9001;
			_canvasRect = _canvasGO.GetComponent<RectTransform>();
			CanvasScaler val = _canvasGO.AddComponent<CanvasScaler>();
			val.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			val.referenceResolution = new Vector2(1920f, 1080f);
			val.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
			GameObject gameObject = Child("SpeedTag", _canvasGO);
			_panelRect = gameObject.GetComponent<RectTransform>();
			RectTransform panelRect = _panelRect;
			RectTransform panelRect2 = _panelRect;
			Vector2 vector = (_panelRect.pivot = Vector2.one);
			Vector2 anchorMin = (panelRect2.anchorMax = vector);
			panelRect.anchorMin = anchorMin;
			_panelRect.sizeDelta = new Vector2(158f, 40f);
			GameObject gameObject2 = Child("InsetBackground", gameObject);
			Stretch(gameObject2.GetComponent<RectTransform>(), 6f);
			Image val2 = gameObject2.AddComponent<Image>();
			((Graphic)val2).color = new Color(0.035f, 0.105f, 0.16f, 0.92f);
			((Graphic)val2).raycastTarget = false;
			GameObject gameObject3 = Child("SpeedText", gameObject);
			Stretch(gameObject3.GetComponent<RectTransform>(), 10f);
			_text = gameObject3.AddComponent<Text>();
			_text.font = DaveDiverMapOnly.Helpers.HudFont.Current;
			_text.fontSize = 14;
			_text.alignment = TextAnchor.MiddleCenter;
			((Graphic)_text).raycastTarget = false;
			((Graphic)_text).color = new Color(0.96f, 0.94f, 0.69f);
			_frame = new PixelMapFrame(gameObject, sidebarOnly: true);
			_canvasGO.SetActive(value: false);
		}
		catch
		{
			_frame?.Clear();
			Object.Destroy(_canvasGO);
			throw;
		}
	}

	internal void Show(float multiplier, bool suspended)
	{
		bool flag = I18n.IsChinese();
		string text = (flag ? "速度 ×" : "Speed ×");
		string text2 = multiplier.ToString("0.#", CultureInfo.InvariantCulture);
		string text3;
		if (suspended)
		{
			text3 = (flag ? "（暂缓）" : " (idle)");
		}
		else
		{
			text3 = "";
		}
		string text4 = text + text2 + text3;
		if (_text.text != text4)
		{
			_text.text = text4;
		}
		float num = 16f;
		if (DiveMap.Enabled.Value && DiveMap.MiniMapEnabled.Value && DiveMap.MiniMapPosition.Value == MiniMapCorner.TopRight)
		{
			InGameManager val = GameInstances.Existing<InGameManager>();
			if ((Object)((val != null) ? val.playerCharacter : null) != null)
			{
				num = DiveMap.MiniMapOffsetY.Value + _canvasRect.rect.height * DiveMap.MapSize.Value + 14f + 8f;
			}
		}
		Vector2 vector = new Vector2(-16f, 0f - num);
		if (_panelRect.anchoredPosition != vector)
		{
			_panelRect.anchoredPosition = vector;
		}
		if (!_visible)
		{
			_canvasGO.SetActive(value: true);
			_visible = true;
		}
	}

	internal void Hide()
	{
		if (_visible)
		{
			_canvasGO.SetActive(value: false);
			_visible = false;
		}
	}

	internal void Dispose()
	{
		_frame.Clear();
		Object.Destroy(_canvasGO);
	}

	private static void Stretch(RectTransform rect, float inset)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = new Vector2(inset, inset);
		rect.offsetMax = new Vector2(0f - inset, 0f - inset);
	}

	private static GameObject Child(string name, GameObject parent)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.AddComponent<RectTransform>().SetParent(parent.transform, worldPositionStays: false);
		return gameObject;
	}
}
