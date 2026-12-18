using System;

namespace DaveDiverMapOnly.Helpers;

internal sealed class SpeedScaleLease
{
	private float _baseline = 1f;

	private float _lastWritten;

	private bool _owns;

	internal static bool Same(float a, float b)
	{
		return Math.Abs(a - b) <= 1E-05f * Math.Max(1f, Math.Max(Math.Abs(a), Math.Abs(b)));
	}

	internal void GameWrote(float actual)
	{
		if (Valid(actual))
		{
			_baseline = actual;
			_owns = false;
		}
	}

	internal float Evaluate(float actual, float multiplier)
	{
		if (!Valid(actual))
		{
			_owns = false;
			return actual;
		}
		if (!_owns || !Same(actual, _lastWritten))
		{
			_baseline = actual;
		}
		if (!Valid(multiplier) || multiplier < 0.5f || multiplier > 3f)
		{
			multiplier = 1f;
		}
		float num = _baseline * multiplier;
		if (!Valid(num))
		{
			_owns = false;
			return actual;
		}
		_lastWritten = num;
		_owns = !Same(num, _baseline);
		return num;
	}

	internal float Release(float actual)
	{
		float result = ((_owns && Same(actual, _lastWritten)) ? _baseline : actual);
		_owns = false;
		return result;
	}

	private static bool Valid(float value)
	{
		return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
	}
}
