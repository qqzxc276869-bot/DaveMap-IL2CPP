namespace DaveDiverMapOnly.Helpers;

internal sealed class MapRenderScheduler
{
	internal const float Interval = 0.05f;

	private float _nextRender = float.NegativeInfinity;

	internal bool ShouldRender(float now, bool force)
	{
		if (!force && now + 0.0001f < _nextRender)
		{
			return false;
		}
		if (force || float.IsNegativeInfinity(_nextRender) || now - _nextRender >= 0.05f)
		{
			_nextRender = now + 0.05f;
		}
		else
		{
			_nextRender += 0.05f;
		}
		return true;
	}

	internal void Reset()
	{
		_nextRender = float.NegativeInfinity;
	}
}
