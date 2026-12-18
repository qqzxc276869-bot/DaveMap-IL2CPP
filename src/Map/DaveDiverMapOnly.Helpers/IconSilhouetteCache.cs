using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal sealed class IconSilhouetteCache
{
	private readonly Dictionary<int, Sprite> _masks = new Dictionary<int, Sprite>();

	private readonly List<Texture2D> _textures = new List<Texture2D>();

	private int _frame = -1;

	private int _created;

	internal Sprite Get(Sprite source)
	{
		if (source == null)
		{
			return null;
		}
		int instanceID = source.GetInstanceID();
		if (_masks.TryGetValue(instanceID, out var value))
		{
			return value;
		}
		if (_frame != Time.frameCount)
		{
			_frame = Time.frameCount;
			_created = 0;
		}
		if (_created >= 4)
		{
			return null;
		}
		_created++;
		try
		{
			value = Create(source);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("[MarkerHighlight] " + source.name + ": " + ex.Message);
		}
		_masks[instanceID] = value;
		return value;
	}

	private Sprite Create(Sprite source)
	{
		Vector2[] vertices = source.vertices;
		Vector2[] uv = source.uv;
		if (vertices == null || uv == null || vertices.Length != uv.Length)
		{
			return null;
		}
		IconUvVertex[] array = new IconUvVertex[vertices.Length];
		float num = 1f;
		float num2 = 1f;
		float num3 = 0f;
		float num4 = 0f;
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new IconUvVertex(vertices[i].x, vertices[i].y, uv[i].x, uv[i].y);
			num = Mathf.Min(num, uv[i].x);
			num2 = Mathf.Min(num2, uv[i].y);
			num3 = Mathf.Max(num3, uv[i].x);
			num4 = Mathf.Max(num4, uv[i].y);
		}
		if (num3 <= num || num4 <= num2 || !IconUvMapping.TryCreate(array, out var result))
		{
			return null;
		}
		Rect rect = source.rect;
		if (rect.width <= 0f || rect.height <= 0f || source.pixelsPerUnit <= 0f)
		{
			return null;
		}
		float num5 = Mathf.Min(1f, 64f / Mathf.Max(rect.width, rect.height));
		int num6 = Mathf.Max(1, Mathf.RoundToInt(rect.width * num5));
		int num7 = Mathf.Max(1, Mathf.RoundToInt(rect.height * num5));
		int num8 = Mathf.Clamp(Mathf.RoundToInt((num3 - num) * (float)source.texture.width), 1, 64);
		int num9 = Mathf.Clamp(Mathf.RoundToInt((num4 - num2) * (float)source.texture.height), 1, 64);
		RenderTexture active = RenderTexture.active;
		RenderTexture renderTexture = null;
		Texture2D texture2D = null;
		Texture2D texture2D2 = null;
		Sprite sprite = null;
		try
		{
			renderTexture = RenderTexture.GetTemporary(num8, num9, 0, RenderTextureFormat.ARGB32);
			Graphics.Blit(source.texture, renderTexture, new Vector2(num3 - num, num4 - num2), new Vector2(num, num2));
			RenderTexture.active = renderTexture;
			texture2D = new Texture2D(num8, num9, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, num8, num9), 0, 0, recalculateMipMaps: false);
			Color32[] pixels = texture2D.GetPixels32();
			Color32[] array2 = new Color32[num6 * num7];
			Vector2 pivot = source.pivot;
			for (int j = 0; j < num7; j++)
			{
				for (int k = 0; k < num6; k++)
				{
					float x = (((float)k + 0.5f) * rect.width / (float)num6 - pivot.x) / source.pixelsPerUnit;
					float y = (((float)j + 0.5f) * rect.height / (float)num7 - pivot.y) / source.pixelsPerUnit;
					result.Map(x, y, out var u, out var v);
					byte a = 0;
					if (u >= num && u <= num3 && v >= num2 && v <= num4)
					{
						int num10 = Mathf.Clamp((int)((u - num) / (num3 - num) * (float)num8), 0, num8 - 1);
						int num11 = Mathf.Clamp((int)((v - num2) / (num4 - num2) * (float)num9), 0, num9 - 1);
						a = pixels[num11 * num8 + num10].a;
					}
					array2[j * num6 + k] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, a);
				}
			}
			texture2D2 = new Texture2D(num6, num7, TextureFormat.RGBA32, mipChain: false);
			texture2D2.name = "MapIconSilhouette";
			texture2D2.filterMode = FilterMode.Bilinear;
			texture2D2.wrapMode = TextureWrapMode.Clamp;
			texture2D2.SetPixels32(array2);
			texture2D2.Apply(updateMipmaps: false, makeNoLongerReadable: false);
			sprite = Sprite.Create(texture2D2, new Rect(0f, 0f, num6, num7), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			texture2D2.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			_textures.Add(texture2D2);
			return sprite;
		}
		finally
		{
			RenderTexture.active = active;
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			if (texture2D != null)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			if (sprite == null && texture2D2 != null)
			{
				UnityEngine.Object.Destroy(texture2D2);
			}
		}
	}

	internal void Clear()
	{
		foreach (Sprite value in _masks.Values)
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
		_masks.Clear();
		_textures.Clear();
		_frame = -1;
		_created = 0;
	}
}
