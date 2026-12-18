using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Helpers;

internal sealed class MarkerViewCache
{
	private sealed class State
	{
		internal RectTransform Rect;

		internal Vector2 Position;

		internal Vector2 Size;

		internal bool HasPosition;

		internal bool HasSize;

		internal bool HasActive;

		internal bool Active;
	}

	private readonly Dictionary<Image, State> _states = new Dictionary<Image, State>();

	private State Get(Image image)
	{
		if (!_states.TryGetValue(image, out var value))
		{
			value = new State
			{
				Rect = ((Graphic)image).rectTransform
			};
			_states.Add(image, value);
		}
		return value;
	}

	internal void Size(Image image, float size)
	{
		State state = Get(image);
		Vector2 vector = new Vector2(size, size);
		if (!state.HasSize || !(state.Size == vector))
		{
			state.Rect.sizeDelta = vector;
			state.Size = vector;
			state.HasSize = true;
		}
	}

	internal void Position(Image image, Vector2 value)
	{
		State state = Get(image);
		if (!state.HasPosition || !(state.Position == value))
		{
			state.Rect.anchoredPosition = value;
			state.Position = value;
			state.HasPosition = true;
		}
	}

	internal void Active(Image image, bool value)
	{
		State state = Get(image);
		if (!state.HasActive || state.Active != value)
		{
			((Component)image).gameObject.SetActive(value);
			state.Active = value;
			state.HasActive = true;
		}
	}

	internal void Clear()
	{
		_states.Clear();
	}
}
