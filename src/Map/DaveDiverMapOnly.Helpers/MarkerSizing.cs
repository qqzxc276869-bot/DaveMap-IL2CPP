using System;

namespace DaveDiverMapOnly.Helpers;

internal static class MarkerSizing
{
	internal const float OverviewScale = 2f / 3f;

	internal static float BigMapScale(float zoom)
	{
		if (float.IsNaN(zoom))
		{
			return 2f / 3f;
		}
		float num = Math.Max(0f, Math.Min(1f, zoom - 1f));
		return 2f / 3f + 0.3333333f * num;
	}
}
