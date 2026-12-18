using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Helpers;

internal sealed class MarkerHighlights
{
	private sealed class Layers
	{
		internal Image Border;

		internal Image Artwork;

		internal Outline Edge;

		internal Sprite Source;

		internal Color Tint;

		internal MarkerOutlineKind Kind;

		internal bool HasApplied;

		internal bool Ready;
	}

	private readonly Dictionary<Image, Layers> _layers = new Dictionary<Image, Layers>();

	private readonly IconSilhouetteCache _cache = new IconSilhouetteCache();

	private const float HighlightOpacity = 0.5f;

	internal void Apply(Image marker, Sprite source, Color tint, MarkerOutlineKind kind = MarkerOutlineKind.Default)
	{
		if (!_layers.TryGetValue(marker, out var value))
		{
			value = new Layers();
			_layers.Add(marker, value);
		}
		bool flag = value.HasApplied && (object)value.Source == source && value.Tint.Equals(tint) && value.Kind == kind;
		if (flag && value.Ready && source != null)
		{
			return;
		}
		Sprite sprite = _cache.Get(source);
		if (sprite == null)
		{
			if (!flag || value.Ready)
			{
				marker.sprite = source;
				((Graphic)marker).color = tint;
				if ((Object)value.Border != null)
				{
					((Component)value.Border).gameObject.SetActive(value: false);
					((Component)value.Artwork).gameObject.SetActive(value: false);
				}
			}
			Remember(value, source, tint, kind, ready: false);
			return;
		}
		if ((Object)value.Border == null)
		{
			value.Border = Child(marker, "FineOutline");
			value.Edge = ((Component)value.Border).gameObject.AddComponent<Outline>();
			value.Artwork = Child(marker, "OriginalIcon");
		}
		marker.sprite = sprite;
		((Graphic)marker).color = Color.clear;
		marker.preserveAspect = true;
		Configure(value.Edge, (kind == MarkerOutlineKind.Aggressive) ? 1f : 0.75f, kind switch
		{
			MarkerOutlineKind.CatchNet => new Color(0f, 1f, 0f, 0.5f),
			MarkerOutlineKind.Aggressive => new Color(1f, 0f, 0f, 0.5f),
			_ => new Color(1f, 1f, 0.92f, 0.5f),
		});
		value.Border.sprite = sprite;
		((Graphic)value.Border).color = Color.clear;
		value.Artwork.sprite = source;
		((Graphic)value.Artwork).color = tint;
		((Component)value.Border).gameObject.SetActive(value: true);
		((Component)value.Artwork).gameObject.SetActive(value: true);
		Remember(value, source, tint, kind, ready: true);
	}

	private static void Remember(Layers layers, Sprite source, Color tint, MarkerOutlineKind kind, bool ready)
	{
		layers.Source = source;
		layers.Tint = tint;
		layers.Kind = kind;
		layers.HasApplied = true;
		layers.Ready = ready;
	}

	private static void Configure(Outline outline, float radius, Color color)
	{
		((Shadow)outline).effectColor = color;
		((Shadow)outline).effectDistance = new Vector2(radius, radius);
		((Shadow)outline).useGraphicAlpha = false;
	}

	private static Image Child(Image marker, string name)
	{
		GameObject gameObject = new GameObject(name);
		RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
		rectTransform.SetParent(((Component)marker).transform, worldPositionStays: false);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		Image val = gameObject.AddComponent<Image>();
		val.preserveAspect = true;
		((Graphic)val).raycastTarget = false;
		return val;
	}

	internal void Clear()
	{
		_layers.Clear();
		_cache.Clear();
	}
}
