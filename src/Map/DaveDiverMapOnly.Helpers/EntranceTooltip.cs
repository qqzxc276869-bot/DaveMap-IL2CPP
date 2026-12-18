using UnityEngine;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Helpers;

internal sealed class EntranceTooltip
{
	private const float Margin = 8f;

	private const float HorizontalPadding = 10f;

	private const float VerticalPadding = 6f;

	private readonly RectTransform _canvas;

	private readonly RectTransform _panel;

	private readonly Text _text;

	private MonoBehaviour _lastTrigger;

	private float _nextTextUpdate;

	private float _lastCanvasWidth;

	internal EntranceTooltip(RectTransform canvas)
	{
		_canvas = canvas;
		GameObject gameObject = new GameObject("EntranceTooltip");
		gameObject.SetActive(value: false);
		_panel = gameObject.AddComponent<RectTransform>();
		_panel.SetParent(canvas, worldPositionStays: false);
		_panel.anchorMin = (_panel.anchorMax = canvas.pivot);
		_panel.pivot = Vector2.zero;
		Image val = gameObject.AddComponent<Image>();
		((Graphic)val).color = new Color(0.035f, 0.105f, 0.16f, 0.96f);
		((Graphic)val).raycastTarget = false;
		Outline val2 = gameObject.AddComponent<Outline>();
		((Shadow)val2).effectColor = new Color(0.34f, 0.61f, 0.68f, 0.95f);
		((Shadow)val2).effectDistance = new Vector2(1f, 1f);
		((Shadow)val2).useGraphicAlpha = false;
		GameObject gameObject2 = new GameObject("Destination");
		RectTransform component = gameObject2.AddComponent<RectTransform>();
		component.SetParent(_panel, worldPositionStays: false);
		component.anchorMin = (component.anchorMax = Vector2.zero);
		component.pivot = Vector2.zero;
		component.anchoredPosition = new Vector2(10f, 6f);
		_text = gameObject2.AddComponent<Text>();
		_text.font = DaveDiverMapOnly.Helpers.HudFont.Current;
		_text.fontSize = 14;
		_text.alignment = TextAnchor.MiddleLeft;
		((Graphic)_text).color = new Color(0.91f, 0.95f, 0.96f);
		_text.supportRichText = false;
		((Graphic)_text).raycastTarget = false;
	}

	internal void Show(MonoBehaviour trigger, Vector2 pointer, float now)
	{
		Rect rect = _canvas.rect;
		if (rect.width <= 36f || rect.height <= 16f)
		{
			Hide();
			return;
		}
		if (_lastTrigger != trigger || now >= _nextTextUpdate || rect.width != _lastCanvasWidth)
		{
			_lastTrigger = trigger;
			_nextTextUpdate = now + 1f;
			string text = EntranceDestinations.Describe(trigger);
			if (text != _text.text || rect.width != _lastCanvasWidth)
			{
				_lastCanvasWidth = rect.width;
				_text.text = text;
				float b = Mathf.Min(340f, rect.width - 36f);
				float num = Mathf.Min(Mathf.Ceil(_text.preferredWidth) + 1f, b);
				((Graphic)_text).rectTransform.sizeDelta = new Vector2(num, 30f);
				float num2 = Mathf.Ceil(_text.preferredHeight);
				((Graphic)_text).rectTransform.sizeDelta = new Vector2(num, num2);
				_panel.sizeDelta = new Vector2(num + 20f, num2 + 12f);
			}
		}
		Vector2 sizeDelta = _panel.sizeDelta;
		float num3 = pointer.x + 14f;
		float num4 = pointer.y + 12f;
		if (num3 + sizeDelta.x > rect.xMax - 8f)
		{
			num3 = pointer.x - 14f - sizeDelta.x;
		}
		if (num4 + sizeDelta.y > rect.yMax - 8f)
		{
			num4 = pointer.y - 12f - sizeDelta.y;
		}
		Vector2 vector = new Vector2(Mathf.Clamp(num3, rect.xMin + 8f, Mathf.Max(rect.xMin + 8f, rect.xMax - 8f - sizeDelta.x)), Mathf.Clamp(num4, rect.yMin + 8f, Mathf.Max(rect.yMin + 8f, rect.yMax - 8f - sizeDelta.y)));
		if (_panel.anchoredPosition != vector)
		{
			_panel.anchoredPosition = vector;
		}
		if (!_panel.gameObject.activeSelf)
		{
			_panel.gameObject.SetActive(value: true);
		}
	}

	internal void Hide()
	{
		_lastTrigger = null;
		if (_panel.gameObject.activeSelf)
		{
			_panel.gameObject.SetActive(value: false);
		}
	}
}
