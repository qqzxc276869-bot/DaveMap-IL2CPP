using System;
using System.Collections.Generic;
using System.Reflection;
using Common;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal sealed class RegionEntrances
{
	private static class TaskExitContract
	{
		internal static readonly PropertyInfo TaskId = Resolve();

		private static PropertyInfo Resolve()
		{
			Type typeFromHandle = typeof(SceneExitTriggerTaskClear);
			PropertyInfo field = typeFromHandle.GetProperty("m_TaskID", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field?.PropertyType != typeof(int))
			{
				throw new MissingFieldException(typeFromHandle.FullName, "m_TaskID (int)");
			}
			return field;
		}
	}

	internal const string LegendKey = "Region Entrance";

	internal static readonly Color Color = new Color(0.35f, 0.86f, 0.84f);

	private readonly List<(MonoBehaviour trigger, Collider2D collider, int? task)> _triggers = new List<(MonoBehaviour, Collider2D, int?)>();

	private readonly Dictionary<Vector2, MonoBehaviour> _positions = new Dictionary<Vector2, MonoBehaviour>();

	private float _nextDiscovery = float.NegativeInfinity;

	private int _lastCount = -1;

	internal Dictionary<Vector2, MonoBehaviour>.KeyCollection Collect()
	{
		if (Time.unscaledTime >= _nextDiscovery)
		{
			_nextDiscovery = Time.unscaledTime + 5f;
			_triggers.Clear();
			Discover<SceneEnterTrigger>();
			Discover<SceneExitTrigger>();
			Discover<SceneExitTriggerTaskClear>();
			Discover<BossSceneEntryTrigger>();
		}
		_positions.Clear();
		MissionManager val = null;
		foreach (var (monoBehaviour, collider2D, num) in _triggers)
		{
			if (monoBehaviour == null || !monoBehaviour.isActiveAndEnabled)
			{
				continue;
			}
			if (num.HasValue)
			{
				if ((UnityEngine.Object)val == null)
				{
					val = GameInstances.Existing<MissionManager>();
				}
				if ((UnityEngine.Object)val == null || !val.IsClearTask(num.Value))
				{
					continue;
				}
			}
			if (!(collider2D != null) || collider2D.isActiveAndEnabled)
			{
				Vector3 vector = ((collider2D != null) ? collider2D.bounds.center : monoBehaviour.transform.position);
				Vector2 key = vector;
				if (!_positions.ContainsKey(key))
				{
					_positions.Add(key, monoBehaviour);
				}
			}
		}
		if (_lastCount != _positions.Count)
		{
			_lastCount = _positions.Count;
			Plugin.Debug($"[RegionEntrance] active={_lastCount}");
		}
		return _positions.Keys;
	}

	internal MonoBehaviour TriggerAt(Vector2 position)
	{
		MonoBehaviour value;
		return _positions.TryGetValue(position, out value) ? value : null;
	}

	private void Discover<T>() where T : MonoBehaviour
	{
		T[] array = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (T val in array)
		{
			if (!(val == null) && val.gameObject.scene.isLoaded)
			{
				int? item = null;
				if (val is SceneExitTriggerTaskClear)
				{
					item = (int)TaskExitContract.TaskId.GetValue(val);
				}
				_triggers.Add((val, val.GetComponent<Collider2D>(), item));
			}
		}
	}

	internal void Clear()
	{
		_triggers.Clear();
		_positions.Clear();
		_nextDiscovery = float.NegativeInfinity;
		_lastCount = -1;
	}
}
