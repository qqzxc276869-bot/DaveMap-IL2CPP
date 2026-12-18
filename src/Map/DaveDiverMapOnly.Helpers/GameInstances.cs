using System.Reflection;

namespace DaveDiverMapOnly.Helpers;

internal static class GameInstances
{
	private static class Cache<T> where T : class
	{
		internal static readonly PropertyInfo Instance = typeof(Singleton<>).MakeGenericType(typeof(T)).GetProperty("_instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
	}

	internal static T Existing<T>() where T : class
	{
		return Cache<T>.Instance?.GetValue(null) as T;
	}
}
