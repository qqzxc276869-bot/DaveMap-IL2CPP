using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal sealed class MapPropIcons
{
	private readonly Dictionary<PropIconKind, Sprite> _sprites = new Dictionary<PropIconKind, Sprite>();

	private readonly List<Texture2D> _textures = new List<Texture2D>();

	internal Sprite Get(PropIconKind kind)
	{
		if (_sprites.TryGetValue(kind, out var value))
		{
			return value;
		}
		Texture2D texture2D = null;
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PropIconClassifier.ResourceName(kind));
			if (stream == null)
			{
				throw new InvalidDataException("Missing embedded map icon: " + kind);
			}
			using MemoryStream memoryStream = new MemoryStream();
			stream.CopyTo(memoryStream);
			texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
			if (!texture2D.LoadImage(memoryStream.ToArray()))
			{
				throw new InvalidDataException("Invalid PNG: " + kind);
			}
			texture2D.name = "MapOriginalProp_" + kind;
			texture2D.filterMode = FilterMode.Point;
			texture2D.wrapMode = TextureWrapMode.Clamp;
			Rect rect = new Rect(0f, 0f, texture2D.width, texture2D.height);
			if (kind == PropIconKind.Player)
			{
				Color32[] pixels = texture2D.GetPixels32();
				rect = PlayerIconPixels.Prepare(pixels, texture2D.width, texture2D.height);
				texture2D.SetPixels32(pixels);
				texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			}
			Sprite sprite = Sprite.Create(texture2D, rect, new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			_sprites.Add(kind, sprite);
			_textures.Add(texture2D);
			return sprite;
		}
		catch (Exception ex)
		{
			if (texture2D != null)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			_sprites[kind] = null;
			Plugin.Log.LogWarning("[MapPropIcons] " + ex.Message);
			return null;
		}
	}

	internal void Clear()
	{
		foreach (Sprite value in _sprites.Values)
		{
			if (value != null)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		foreach (Texture2D texture in _textures)
		{
			if (texture != null)
			{
				UnityEngine.Object.Destroy(texture);
			}
		}
		_sprites.Clear();
		_textures.Clear();
	}
}
