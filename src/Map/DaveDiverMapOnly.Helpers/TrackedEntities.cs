using System.Collections.Generic;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class TrackedEntities<T> where T : Object
{
	private sealed class NativeIdentity : IEqualityComparer<T> {
        public bool Equals(T a,T b) {
            if(ReferenceEquals(a,b)) return true;
            if(a is null || b is null) return false;
            return a.Pointer == b.Pointer;
        }
        public int GetHashCode(T item) => item is null ? 0 : item.Pointer.GetHashCode();
    }
    internal static readonly HashSet<T> All = new HashSet<T>(new NativeIdentity());

	internal static void Purge()
	{
		All.RemoveWhere((T entity) => entity == null);
	}
}
