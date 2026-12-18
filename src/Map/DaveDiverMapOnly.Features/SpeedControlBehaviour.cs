using System;
using System.Runtime.CompilerServices;
using DaveDiverMapOnly.Helpers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Features;

public sealed class SpeedControlBehaviour : MonoBehaviour
{
	public SpeedControlBehaviour(System.IntPtr ptr) : base(ptr) { }
	private readonly SpeedState _state = new SpeedState();

	private readonly SpeedScaleLease _lease = new SpeedScaleLease();

	private SpeedIndicator _indicator;

	private float _toastUntil;

	private float _nextUiRefresh;

	private bool _contextReady;

	private bool _suspended;

	private bool _indicatorFailed;

	private bool _quitting;

	private void Awake()
	{
		SpeedControl.Instance = this;
		_state.Configure(SpeedControl.Multiplier.Value);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	internal void GameTimeWritten()
	{
		_lease.GameWrote(Time.timeScale);
		ApplySpeed();
	}

	private void LateUpdate()
	{
		if (!Compatibility.Speed.Available)
		{
			return;
		}
		try
		{
			if (_quitting || !SpeedControl.Enabled.Value)
			{
				_state.Stop();
				Release();
				_indicator?.Hide();
				return;
			}
			_state.Configure(SpeedControl.Multiplier.Value);
			_contextReady = ReadContext(out _suspended);
			bool flag = _contextReady && Application.isFocused;
			bool flag2 = flag && Pressed(SpeedControl.ToggleKey.Value);
			bool flag3 = flag && Pressed(SpeedControl.DecreaseKey.Value);
			bool flag4 = flag && Pressed(SpeedControl.IncreaseKey.Value);
			if ((flag2 | flag3 | flag4) && !IsEditingText())
			{
				bool flag5 = false;
				if (flag2)
				{
					_state.Toggle();
					flag5 = true;
				}
				else if (flag3)
				{
					_state.Step(-1);
					flag5 = true;
				}
				else if (flag4)
				{
					_state.Step(1);
					flag5 = true;
				}
				if (flag5)
				{
					if (!SpeedScaleLease.Same(SpeedControl.Multiplier.Value, _state.Selected))
					{
						SpeedControl.Multiplier.Value = _state.Selected;
					}
					_toastUntil = Time.unscaledTime + 2f;
					_nextUiRefresh = 0f;
				}
			}
			ApplySpeed(refreshContext: false);
			if (!(Time.unscaledTime >= _nextUiRefresh))
			{
				return;
			}
			_nextUiRefresh = Time.unscaledTime + 0.2f;
			try
			{
				RefreshIndicator();
			}
			catch (Exception ex)
			{
				_indicatorFailed = true;
				try
				{
					_indicator?.Dispose();
				}
				catch
				{
				}
				_indicator = null;
				Plugin.Log.LogWarning("[SpeedControl] Indicator disabled: " + ex.Message);
			}
		}
		catch (Exception error)
		{
			Compatibility.Speed.Report(error, Time.unscaledTime);
			StopAfterFailure();
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	internal void StopAfterFailure()
	{
		_contextReady = false;
		if (!Compatibility.Speed.Available)
		{
			_state.Stop();
		}
		Release();
		_indicator?.Hide();
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ApplySpeed(bool refreshContext = true)
	{
		if (refreshContext)
		{
			_contextReady = ReadContext(out _suspended);
		}
		bool flag = !_quitting && SpeedControl.Enabled.Value && _contextReady && !_suspended;
		float num = _lease.Evaluate(Time.timeScale, flag ? _state.Multiplier : 1f);
		if (!float.IsNaN(num) && !float.IsInfinity(num) && !SpeedScaleLease.Same(Time.timeScale, num))
		{
			Time.timeScale = num;
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void Release()
	{
		float timeScale = Time.timeScale;
		float num = _lease.Release(timeScale);
		if (!float.IsNaN(num) && !float.IsInfinity(num) && !SpeedScaleLease.Same(timeScale, num))
		{
			Time.timeScale = num;
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshIndicator()
	{
		if (_indicatorFailed)
		{
			return;
		}
		if (!SpeedControl.ShowIndicator.Value || !_contextReady || !Application.isFocused || (!_state.Active && !(Time.unscaledTime < _toastUntil)))
		{
			_indicator?.Hide();
			return;
		}
		if (_indicator == null)
		{
			_indicator = new SpeedIndicator();
		}
		_indicator.Show(_state.Multiplier, _state.Active && _suspended);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static bool Pressed(KeyCode key)
	{
		return key != KeyCode.None && Input.GetKeyDown(key);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static bool IsEditingText()
	{
		EventSystem current = EventSystem.current;
		GameObject gameObject = (((UnityEngine.Object)current != null) ? current.currentSelectedGameObject : null);
		return gameObject != null && ((UnityEngine.Object)gameObject.GetComponent<InputField>() != null || gameObject.GetComponent("TMPro.TMP_InputField") != null);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static bool ReadContext(out bool suspended)
	{
		suspended = true;
		GlobalSceneLoader val = GameInstances.Existing<GlobalSceneLoader>();
		SceneLoader val2 = (((UnityEngine.Object)val != null) ? val.sceneLoader : null);
		if ((UnityEngine.Object)val2 != null && val2.IsChangingScene)
		{
			return false;
		}
		if (SingletonNoMono<TimeManager>.hasInstance)
		{
			TimeManager s_Instance = SingletonNoMono<TimeManager>.s_Instance;
			if (s_Instance != null && (s_Instance.isGamePause || s_Instance.IsStopped))
			{
				return true;
			}
		}
		MainCanvasManager val3 = GameInstances.Existing<MainCanvasManager>();
		if ((UnityEngine.Object)val3 != null && (val3.IsQuickPause || ((UnityEngine.Object)val3.pausePopupPanel != null && ((Component)val3.pausePopupPanel).gameObject.activeInHierarchy)))
		{
			return true;
		}
		suspended = false;
		return true;
	}

	private void OnApplicationFocus(bool focused)
	{
		if (!focused)
		{
			_indicator?.Hide();
		}
		else
		{
			_nextUiRefresh = 0f;
		}
	}

	private void OnApplicationQuit()
	{
		_quitting = true;
		_state.Stop();
		Release();
		_indicator?.Hide();
	}

	private void OnDisable()
	{
		Release();
		_indicator?.Hide();
	}

	private void OnDestroy()
	{
		Release();
		_indicator?.Dispose();
		_indicator = null;
		if ((object)SpeedControl.Instance == this)
		{
			SpeedControl.Instance = null;
		}
	}
}
