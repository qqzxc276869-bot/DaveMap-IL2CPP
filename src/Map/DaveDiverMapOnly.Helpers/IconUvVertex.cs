namespace DaveDiverMapOnly.Helpers;

internal readonly struct IconUvVertex
{
	internal readonly float X;

	internal readonly float Y;

	internal readonly float U;

	internal readonly float V;

	internal IconUvVertex(float x, float y, float u, float v)
	{
		X = x;
		Y = y;
		U = u;
		V = v;
	}
}
