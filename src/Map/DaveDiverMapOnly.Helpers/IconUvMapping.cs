using System;

namespace DaveDiverMapOnly.Helpers;

internal readonly struct IconUvMapping
{
	private readonly float _ux;

	private readonly float _uy;

	private readonly float _uc;

	private readonly float _vx;

	private readonly float _vy;

	private readonly float _vc;

	private IconUvMapping(float ux, float uy, float uc, float vx, float vy, float vc)
	{
		_ux = ux;
		_uy = uy;
		_uc = uc;
		_vx = vx;
		_vy = vy;
		_vc = vc;
	}

	internal void Map(float x, float y, out float u, out float v)
	{
		u = _ux * x + _uy * y + _uc;
		v = _vx * x + _vy * y + _vc;
	}

	internal static bool TryCreate(IconUvVertex[] points, out IconUvMapping result)
	{
		result = default;
		if (points == null || points.Length < 3)
		{
			return false;
		}
		IconUvVertex iconUvVertex = points[0];
		for (int i = 1; i < points.Length; i++)
		{
			for (int j = i + 1; j < points.Length; j++)
			{
				IconUvVertex iconUvVertex2 = points[i];
				IconUvVertex iconUvVertex3 = points[j];
				float num = iconUvVertex2.X - iconUvVertex.X;
				float num2 = iconUvVertex2.Y - iconUvVertex.Y;
				float num3 = iconUvVertex3.X - iconUvVertex.X;
				float num4 = iconUvVertex3.Y - iconUvVertex.Y;
				float num5 = num * num4 - num3 * num2;
				if (!(Math.Abs(num5) < 1E-08f))
				{
					float num6 = iconUvVertex2.U - iconUvVertex.U;
					float num7 = iconUvVertex3.U - iconUvVertex.U;
					float num8 = iconUvVertex2.V - iconUvVertex.V;
					float num9 = iconUvVertex3.V - iconUvVertex.V;
					float num10 = (num6 * num4 - num7 * num2) / num5;
					float num11 = (num * num7 - num3 * num6) / num5;
					float num12 = (num8 * num4 - num9 * num2) / num5;
					float num13 = (num * num9 - num3 * num8) / num5;
					result = new IconUvMapping(num10, num11, iconUvVertex.U - num10 * iconUvVertex.X - num11 * iconUvVertex.Y, num12, num13, iconUvVertex.V - num12 * iconUvVertex.X - num13 * iconUvVertex.Y);
					return true;
				}
			}
		}
		return false;
	}
}
