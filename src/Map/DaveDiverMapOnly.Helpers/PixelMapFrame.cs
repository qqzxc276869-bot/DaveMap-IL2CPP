using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Helpers;

internal sealed class PixelMapFrame
{
	internal const float Outset = 14f;

	internal const float SidebarGap = 20f;

	private const float ArtworkScale = 0.75f;

	private readonly List<Sprite> _sprites = new List<Sprite>();

	private readonly List<Texture2D> _textures = new List<Texture2D>();

	private readonly Dictionary<string, Sprite> _loaded = new Dictionary<string, Sprite>();

	internal PixelMapFrame(GameObject container, bool sidebarOnly = false)
	{
		try
		{
			if (sidebarOnly)
			{
				AddSidebar(container);
				return;
			}
			Image val = Image(container, "OriginalDesignFrame", Load("frame", new Vector4(48f, 48f, 48f, 48f)));
			RectTransform rectTransform = ((Graphic)val).rectTransform;
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.offsetMin = new Vector2(-14f, -14f);
			rectTransform.offsetMax = new Vector2(14f, 14f);
			val.type = UnityEngine.UI.Image.Type.Sliced;
			val.fillCenter = false;
			Sprite sprite = Load("warning", Vector4.zero);
			Image val2 = Image(container, "OriginalWarningStripe", sprite);
			RectTransform rectTransform2 = ((Graphic)val2).rectTransform;
			Vector2 anchorMin = (((Graphic)val2).rectTransform.anchorMax = new Vector2(0.5f, 1f));
			rectTransform2.anchorMin = anchorMin;
			((Graphic)val2).rectTransform.pivot = new Vector2(0.5f, 1f);
			((Graphic)val2).rectTransform.sizeDelta = new Vector2(sprite.rect.width * 0.75f, sprite.rect.height * 0.75f);
			((Graphic)val2).rectTransform.anchoredPosition = new Vector2(0f, 14.75f);
		}
		catch (System.Exception e)
		{
			Clear();
			Plugin.Log.LogWarning("Map border disabled: " + e.Message);
		}
	}

	private static Image Image(GameObject parent, string name, Sprite sprite)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.AddComponent<RectTransform>().SetParent(parent.transform, worldPositionStays: false);
		Image val = gameObject.AddComponent<Image>();
		val.sprite = sprite;
		((Graphic)val).color = Color.white;
		((Graphic)val).raycastTarget = false;
		return val;
	}

	private Sprite Load(string name, Vector4 border)
	{
		if (_loaded.TryGetValue(name, out var value))
		{
			return value;
		}
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MapFrame." + name + ".png");
		if (stream == null)
		{
			throw new InvalidDataException("Missing selected map frame artwork: " + name);
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
		_textures.Add(texture2D);
		if (!texture2D.LoadImage(memoryStream.ToArray()))
		{
			throw new InvalidDataException("Invalid selected map frame PNG: " + name);
		}
		texture2D.name = "MapFrameOriginal_" + name;
		texture2D.filterMode = FilterMode.Point;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 133.33333f, 0u, SpriteMeshType.FullRect, border);
		_sprites.Add(sprite);
		_loaded.Add(name, sprite);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return sprite;
	}

	internal void AddSidebar(GameObject panel)
	{
		Image val = Image(panel, "SidebarMetalRim", Load("frame", new Vector4(48f, 48f, 48f, 48f)));
		((Graphic)val).rectTransform.anchorMin = Vector2.zero;
		((Graphic)val).rectTransform.anchorMax = Vector2.one;
		RectTransform rectTransform = ((Graphic)val).rectTransform;
		Vector2 offsetMin = (((Graphic)val).rectTransform.offsetMax = Vector2.zero);
		rectTransform.offsetMin = offsetMin;
		val.type = UnityEngine.UI.Image.Type.Sliced;
		val.fillCenter = false;
		val.pixelsPerUnitMultiplier = 2f;
	}

	internal void Clear()
	{
		foreach (Sprite sprite in _sprites)
		{
			if (sprite != null)
			{
				Object.Destroy(sprite);
			}
		}
		foreach (Texture2D texture in _textures)
		{
			if (texture != null)
			{
				Object.Destroy(texture);
			}
		}
		_sprites.Clear();
		_textures.Clear();
		_loaded.Clear();
	}
}
