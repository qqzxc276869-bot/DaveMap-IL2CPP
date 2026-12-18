using System.Collections.Generic;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal sealed class RendererVisibilityScope
{
	private readonly List<(Renderer renderer, bool enabled)> _states = new List<(Renderer, bool)>();

	internal void Hide(List<Renderer> renderers)
	{
		_states.Clear();
		foreach (Renderer renderer in renderers)
		{
			try
			{
				if (!(renderer == null))
				{
					bool enabled = renderer.enabled;
					_states.Add((renderer, enabled));
					if (enabled)
					{
						renderer.enabled = false;
					}
				}
			}
			catch
			{
			}
		}
	}

	internal void Restore()
	{
		foreach (var state in _states)
		{
			try
			{
				if (state.renderer != null && state.renderer.enabled != state.enabled)
				{
					state.renderer.enabled = state.enabled;
				}
			}
			catch
			{
			}
		}
		_states.Clear();
	}
}
