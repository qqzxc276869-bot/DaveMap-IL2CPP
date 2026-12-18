using System;

namespace DaveDiverMapOnly.Helpers;

internal sealed class SpeedState
{
	private static readonly float[] Steps = new float[5] { 0.5f, 1f, 1.5f, 2f, 3f };

	internal bool Active { get; private set; }

	internal float Selected { get; private set; } = 2f;

	internal float Multiplier => Active ? Selected : 1f;

	internal void Configure(float selected)
	{
		float num = ((float.IsNaN(selected) || float.IsInfinity(selected)) ? 2f : Math.Max(0.5f, Math.Min(3f, selected)));
		if (Math.Abs(num - 1f) > 1E-05f)
		{
			Selected = num;
		}
	}

	internal void Toggle()
	{
		Active = !Active;
	}

	internal void Stop()
	{
		Active = false;
	}

	internal void Step(int direction)
	{
		float multiplier = Multiplier;
		float num = multiplier;
		if (direction > 0)
		{
			float[] steps = Steps;
			foreach (float num2 in steps)
			{
				if (num2 > multiplier + 0.001f)
				{
					num = num2;
					break;
				}
			}
		}
		else if (direction < 0)
		{
			for (int num3 = Steps.Length - 1; num3 >= 0; num3--)
			{
				if (Steps[num3] < multiplier - 0.001f)
				{
					num = Steps[num3];
					break;
				}
			}
		}
		if (Math.Abs(num - 1f) > 1E-05f)
		{
			Selected = num;
		}
		Active = Math.Abs(num - 1f) > 1E-05f;
	}
}
