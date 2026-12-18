using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;
using DR;
using DR.AI;
using DaveDiverMapOnly.Helpers;
using Interaction.Escape;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DaveDiverMapOnly.Features;

public class DiveMapBehaviour : MonoBehaviour
{
	public DiveMapBehaviour(System.IntPtr ptr) : base(ptr) { }
	private enum MarkerShape
	{
		Circle,
		Diamond,
		Triangle,
		Square
	}

	private static readonly Dictionary<MarkerShape, Sprite> _shapeSprites = new Dictionary<MarkerShape, Sprite>();

	private Camera _mapCamera;

	private RenderTexture _renderTexture;

	private GameObject _canvasGO;

	private Canvas _canvas;

	private RectTransform _canvasRect;

	private bool _canvasVisible;

	private bool _layoutValid;

	private (bool, float, float, float, float, float, MiniMapCorner, float, float) _layoutState;

	private float _nextLanguageCheck;

	private readonly MapRenderScheduler _renderScheduler = new MapRenderScheduler();

	private readonly RendererVisibilityScope _rendererVisibility = new RendererVisibilityScope();

	private readonly MarkerViewCache _markerViews = new MarkerViewCache();

	private bool _forceMapRender = true;

	private float _nextCameraErrorLog;

	private float _nextSetupAttempt;

	private Vector2 _markerPanelSize;

	private RectTransform _containerRT;

	private RawImage _mapImage;

	private Image _borderImage;

	private PixelMapFrame _mapFrame;

	private RectTransform _markerPanel;

	private GameObject _legendPanel;

	private GameObject _helpPanel;

	private List<(Text text, string key)> _legendTexts;

	private readonly Dictionary<string, Image> _legendIcons = new Dictionary<string, Image>();

	private const float SidebarWidth = 208f;

	private List<(Text text, string key)> _helpTexts;

	private bool _legendLangChinese = true;

	private Image _playerMarker;

	private List<Image> _escapeMarkers;

	private List<Image> _entityMarkers;

	private const int MaxEntityMarkers = 1000;

	private const float MiniMarkerPlayer = 20f;

	private const float MiniMarkerEscape = 10f;

	private const float MiniMarkerEntity = 7f;

	private const float BigMarkerPlayer = 28f;

	private const float BigMarkerEscape = 12f;

	private const float BigMarkerEntity = 8f;

	private float _nextEscapeScan = float.NegativeInfinity;

	private List<Vector3> _escapeScratch = new List<Vector3>();

	private List<Vector3> _escapePosCache;

	private List<(Vector3 pos, Color color, MarkerShape shape, PropIconKind kind)> _staticCache;

	private List<(Transform tr, Vector3 lastPos, Color color, MarkerShape shape, Sprite icon, MarkerOutlineKind outline)> _fishCache;

	private List<(Vector3 pos, Color color, MarkerShape shape, Sprite icon)> _oreCache;

	private int _cachedEntityCount;

	private readonly GameIconProvider _gameIcons = new GameIconProvider();

	private readonly MapPropIcons _propIcons = new MapPropIcons();

	private readonly RegionEntrances _regionEntrances = new RegionEntrances();

	private EntranceTooltip _entranceTooltip;

	private readonly MarkerHighlights _highlights = new MarkerHighlights();

	private readonly DistantFishDiscovery _distantFishDiscovery = new DistantFishDiscovery();

	private float _nextDistantStatusLog = float.NegativeInfinity;

	private List<Renderer> _nightOverlayRenderers;

	private bool _nightOverlayScanned;

	private bool _showBigMap;

	private bool _lastBigMap;

	private float _bigMapZoom = 1f;

	private float _bigMapSidebarWidth;

	private Vector2 _bigMapPanCenter;

	private bool _isDragging;

	private Vector2 _dragStartMouse;

	private Vector2 _dragStartPan;

	private bool _wasInGame;

	private float _scanTimer;

	private float _levelAspect;

	private float _fullOrthoSize;

	private float _cameraZ;

	private Vector2 _boundsMin;

	private Vector2 _boundsMax;

	private Vector2 _viewMin;

	private Vector2 _viewMax;

	private int _frameCount;

	private int _prevEscapeIdx;

	private int _prevEntityIdx;

	private HashSet<string> _fishDebugLogged;

	private bool _chestDebugDone;

	private const float MinScanInterval = 1f;

	private const int TexBaseHeight = 256;

	private const int TexBigHeight = 1024;

	private int _currentTexSize;

	private const float BaseMiniMapOrtho = 45f;

	private float _nextMapUpdateAttempt;

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static Sprite GetShapeSprite(MarkerShape shape)
	{
		if (_shapeSprites.TryGetValue(shape, out var value) && value != null)
		{
			return value;
		}
		Texture2D texture2D = new Texture2D(20, 20, TextureFormat.RGBA32, mipChain: false);
		texture2D.filterMode = FilterMode.Bilinear;
		for (int i = 0; i < 20; i++)
		{
			for (int j = 0; j < 20; j++)
			{
				float num = (float)j - 9.5f;
				float num2 = (float)i - 9.5f;
				float num3;
				switch (shape)
				{
				case MarkerShape.Circle:
					num3 = Mathf.Sqrt(num * num + num2 * num2) - 7f;
					break;
				case MarkerShape.Diamond:
					num3 = Mathf.Abs(num) + Mathf.Abs(num2) - 7f;
					break;
				case MarkerShape.Triangle:
				{
					float value2 = ((float)i - 2.5f) / 14f;
					value2 = Mathf.Clamp01(value2);
					float num4 = 7f * value2;
					num3 = Mathf.Abs(num) - num4;
					if ((float)i > 16.5f)
					{
						num3 = Mathf.Max(num3, (float)i - 16.5f);
					}
					if ((float)i < 2.5f)
					{
						num3 = Mathf.Max(num3, 2.5f - (float)i);
					}
					break;
				}
				default:
					num3 = Mathf.Max(Mathf.Abs(num), Mathf.Abs(num2)) - 7f;
					break;
				}
				Color32 color;
				if (num3 < -1.5f)
				{
					color = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				}
				else if (num3 < 0.5f)
				{
					color = new Color32(20, 20, 20, 240);
				}
				else if (num3 < 2.5f)
				{
					float num5 = (num3 - 0.5f) / 2f;
					byte a = (byte)(160f * (1f - num5));
					color = new Color32(0, 0, 0, a);
				}
				else
				{
					color = new Color32(0, 0, 0, 0);
				}
				texture2D.SetPixel(j, i, color);
			}
		}
		texture2D.Apply(updateMipmaps: false);
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, 20f, 20f), new Vector2(0.5f, 0.5f), 20f);
		_shapeSprites[shape] = sprite;
		return sprite;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void EnsureLists()
	{
		if (_escapeMarkers == null)
		{
			_escapeMarkers = new List<Image>();
		}
		if (_entityMarkers == null)
		{
			_entityMarkers = new List<Image>();
		}
		if (_escapePosCache == null)
		{
			_escapePosCache = new List<Vector3>();
		}
		if (_staticCache == null)
		{
			_staticCache = new List<(Vector3, Color, MarkerShape, PropIconKind)>();
		}
		if (_fishCache == null)
		{
			_fishCache = new List<(Transform, Vector3, Color, MarkerShape, Sprite, MarkerOutlineKind)>();
		}
		if (_oreCache == null)
		{
			_oreCache = new List<(Vector3, Color, MarkerShape, Sprite)>();
		}
		if (_nightOverlayRenderers == null)
		{
			_nightOverlayRenderers = new List<Renderer>();
		}
		if (_legendTexts == null)
		{
			_legendTexts = new List<(Text, string)>();
		}
		if (_helpTexts == null)
		{
			_helpTexts = new List<(Text, string)>();
		}
		if (_fishDebugLogged == null)
		{
			_fishDebugLogged = new HashSet<string>();
		}
	}

	private void Update()
	{
		if (!Compatibility.Map.Available || Time.unscaledTime < _nextMapUpdateAttempt)
		{
			return;
		}
		try
		{
			UpdateMap();
		}
		catch (Exception error)
		{
			Compatibility.Map.Report(error, Time.unscaledTime);
			_nextMapUpdateAttempt = Time.unscaledTime + 1f;
			SetCanvasVisible(visible: false);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void UpdateMap()
	{
		if (!DiveMap.Enabled.Value)
		{
			if (_wasInGame || _canvasGO != null || _mapCamera != null)
			{
				Cleanup();
			}
			_wasInGame = false;
			return;
		}
		if (_frameCount < 120)
		{
			_frameCount++;
			return;
		}
		bool flag = false;
		try
		{
			flag = Input.GetKeyDown(DiveMap.ToggleKey.Value);
		}
		catch
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.Escape) && _showBigMap)
		{
			_showBigMap = false;
			flag = false;
			Plugin.Debug("DiveMap: big map closed via ESC");
		}
		bool flag2 = false;
		Camera camera = null;
		try
		{
			InGameManager val = GameInstances.Existing<InGameManager>();
			if ((UnityEngine.Object)val != null && (UnityEngine.Object)val.playerCharacter != null)
			{
				camera = Camera.main;
				if (camera != null)
				{
					flag2 = true;
				}
			}
		}
		catch
		{
		}
		if (flag2 && IsMermanVillageLoaded())
		{
			flag2 = false;
		}
		if (!flag2)
		{
			if (_wasInGame)
			{
				Plugin.Debug("DiveMap: left dive scene");
				Cleanup();
			}
			_wasInGame = false;
			return;
		}
		bool flag3 = false;
		try
		{
			MainCanvasManager val2 = GameInstances.Existing<MainCanvasManager>();
			if ((UnityEngine.Object)val2 != null)
			{
				PausePopupMenuPanel pausePopupPanel = val2.pausePopupPanel;
				if ((UnityEngine.Object)pausePopupPanel != null && ((Component)pausePopupPanel).gameObject.activeSelf)
				{
					flag3 = true;
				}
			}
		}
		catch
		{
		}
		if (flag3)
		{
			SetCanvasVisible(visible: false);
			return;
		}
		InGameManager val3 = GameInstances.Existing<InGameManager>();
		PlayerCharacter val4 = ((val3 != null) ? val3.playerCharacter : null);
		if ((UnityEngine.Object)val4 != null && (GameObjectStateReader.ScenarioPlaying(val4) || val4.IsActionLock))
		{
			if (_showBigMap)
			{
				_showBigMap = false;
			}
			SetCanvasVisible(visible: false);
			return;
		}
		if (flag)
		{
			_showBigMap = !_showBigMap;
			if (_showBigMap)
			{
				_bigMapZoom = 1f;
				_bigMapPanCenter = new Vector2((_boundsMin.x + _boundsMax.x) / 2f, (_boundsMin.y + _boundsMax.y) / 2f);
				_isDragging = false;
			}
			Plugin.Debug("DiveMap: big map " + (_showBigMap ? "ON" : "OFF"));
		}
		if (!DiveMap.MiniMapEnabled.Value && !_showBigMap)
		{
			SetCanvasVisible(visible: false);
			_wasInGame = true;
			return;
		}
		if (_mapCamera == null)
		{
			if (Time.unscaledTime < _nextSetupAttempt)
			{
				return;
			}
			_nextSetupAttempt = Time.unscaledTime + 5f;
			if (!_wasInGame)
			{
				Plugin.Debug("DiveMap: entered dive scene, creating map...");
			}
			try
			{
				SetupMap(camera);
			}
			catch (Exception error)
			{
				bool showBigMap = _showBigMap;
				Cleanup();
				_nextSetupAttempt = Time.unscaledTime + 5f;
				_showBigMap = showBigMap;
				Compatibility.Map.Report(error, Time.unscaledTime);
				_wasInGame = true;
				return;
			}
		}
		_wasInGame = true;
		if (_mapCamera == null || _canvasGO == null)
		{
			return;
		}
		SetCanvasVisible(visible: true);
		ApplyLayout();
		if (_showBigMap)
		{
			HandleBigMapInput();
		}
		_scanTimer += Time.unscaledDeltaTime;
		if (_scanTimer >= 1f)
		{
			_scanTimer = 0f;
			if (!_nightOverlayScanned)
			{
				ScanNightOverlay();
			}
			ScanEntities();
			if (_showBigMap)
			{
				RefreshLegendIcons();
			}
		}
		if (_renderScheduler.ShouldRender(Time.unscaledTime, _forceMapRender))
		{
			UpdateCamera();
			RenderMapCamera();
			_forceMapRender = false;
		}
		_markerPanelSize = _markerPanel.rect.size;
		UpdatePlayerMarker();
		UpdateMarkerPositions();
		UpdateEntranceTooltip();
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void UpdateEntranceTooltip()
	{
		if (!Compatibility.EntranceTooltip.Available)
		{
			return;
		}
		try
		{
			if (_showBigMap && !_isDragging && Application.isFocused && _staticCache.Count > 0 && _staticCache[0].kind == PropIconKind.RegionEntrance && RectTransformUtility.ScreenPointToLocalPointInRectangle(_markerPanel, Input.mousePosition, _canvas.worldCamera, out var localPoint) && _markerPanel.rect.Contains(localPoint))
			{
				Vector2 cursor = localPoint - _markerPanel.rect.min;
				MonoBehaviour monoBehaviour = HoveredEntrance(cursor);
				if (monoBehaviour != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, Input.mousePosition, _canvas.worldCamera, out var localPoint2))
				{
					if (_entranceTooltip == null)
					{
						_entranceTooltip = new EntranceTooltip(_canvasRect);
					}
					_entranceTooltip.Show(monoBehaviour, localPoint2, Time.unscaledTime);
					return;
				}
			}
			_entranceTooltip?.Hide();
		}
		catch (Exception error)
		{
			Compatibility.EntranceTooltip.Disable(error);
			_entranceTooltip?.Hide();
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private MonoBehaviour HoveredEntrance(Vector2 cursor)
	{
		MonoBehaviour result = null;
		float num = float.PositiveInfinity;
		int num2 = 0;
		foreach (var item in _staticCache)
		{
			if (item.kind != PropIconKind.RegionEntrance || num2 >= 1000)
			{
				break;
			}
			if (!TryGetMarkerPosition(item.pos, out var position))
			{
				continue;
			}
			Rect rect = ((Graphic)_entityMarkers[num2++]).rectTransform.rect;
			Vector2 point = cursor - position;
			if (rect.Contains(point) && !(point.sqrMagnitude >= num))
			{
				MonoBehaviour monoBehaviour = _regionEntrances.TriggerAt(item.pos);
				if (!(monoBehaviour == null))
				{
					result = monoBehaviour;
					num = point.sqrMagnitude;
				}
			}
		}
		return result;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RenderMapCamera()
	{
		EnsureLists();
		try
		{
			_rendererVisibility.Hide(_nightOverlayRenderers);
			_mapCamera.Render();
		}
		catch (Exception ex)
		{
			if (Time.unscaledTime >= _nextCameraErrorLog)
			{
				_nextCameraErrorLog = Time.unscaledTime + 5f;
				ManualLogSource log = Plugin.Log;
				BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(33, 1, out var isEnabled);
				if (isEnabled)
				{
					bepInExErrorLogInterpolatedStringHandler.AppendLiteral("DiveMap: Camera.Render() failed: ");
					bepInExErrorLogInterpolatedStringHandler.AppendFormatted(ex.Message);
				}
				log.LogError(bepInExErrorLogInterpolatedStringHandler);
			}
		}
		finally
		{
			_rendererVisibility.Restore();
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void SetCanvasVisible(bool visible)
	{
		if (!(_canvasGO == null) && _canvasVisible != visible)
		{
			_canvasGO.SetActive(visible);
			_canvasVisible = visible;
			if (visible)
			{
				_forceMapRender = true;
				_scanTimer = 1f;
			}
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanNightOverlay()
	{
		EnsureLists();
		_nightOverlayRenderers.Clear();
		try
		{
			InGameManager val = GameInstances.Existing<InGameManager>();
			PlayerCharacter val2 = ((val != null) ? val.playerCharacter : null);
			if ((UnityEngine.Object)val2 == null)
			{
				return;
			}
			Renderer[] componentsInChildren = ((Component)val2).GetComponentsInChildren<Renderer>(true);
			Renderer[] array = componentsInChildren;
			foreach (Renderer renderer in array)
			{
				if (!(renderer == null) && renderer.gameObject.name.StartsWith("HeadLightOuter"))
				{
					_nightOverlayRenderers.Add(renderer);
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = Plugin.Log;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(36, 1, out var isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("DiveMap: night overlay scan failed: ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(ex.Message);
			}
			log.LogWarning(bepInExWarningLogInterpolatedStringHandler);
		}
		if (_nightOverlayRenderers.Count > 0)
		{
			Plugin.Debug($"DiveMap: found {_nightOverlayRenderers.Count} headlight overlay renderers to hide during map render");
			_nightOverlayScanned = true;
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void SetupMap(Camera mainCam)
	{
		EnsureLists();
		InGameManager val = GameInstances.Existing<InGameManager>();
		if ((UnityEngine.Object)val == null)
		{
			return;
		}
		Bounds boundary = val.GetBoundary();
		_boundsMin = new Vector2(boundary.min.x, boundary.min.y);
		_boundsMax = new Vector2(boundary.max.x, boundary.max.y);
		bool isEnabled;
		try
		{
			CameraSubBoundsCollection subBoundsCollection = val.SubBoundsCollection;
			if ((UnityEngine.Object)subBoundsCollection != null)
			{
				CameraSubBoundsCollection val2 = subBoundsCollection;
				if ((UnityEngine.Object)val2 != null && val2.Count > 0)
				{
					for (int i = 0; i < val2.Count; i++)
					{
						CameraSubBounds val3 = val2[i];
						if (val3 != null)
						{
							Bounds bounds = val3.Bounds;
							_boundsMin = Vector2.Min(_boundsMin, new Vector2(bounds.min.x, bounds.min.y));
							_boundsMax = Vector2.Max(_boundsMax, new Vector2(bounds.max.x, bounds.max.y));
						}
					}
					Plugin.Debug($"DiveMap: merged {val2.Count} sub-bounds");
				}
			}
		}
		catch (Exception ex)
		{
			ManualLogSource log = Plugin.Log;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(32, 1, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("DiveMap: SubBounds scan failed: ");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(ex.Message);
			}
			log.LogWarning(bepInExWarningLogInterpolatedStringHandler);
		}
		float num = _boundsMax.x - _boundsMin.x;
		float num2 = _boundsMax.y - _boundsMin.y;
		if (num <= 1f || num2 <= 1f)
		{
			Bounds currentCameraBounds = val.CurrentCameraBounds;
			Plugin.Debug($"DiveMap: fallback to CurrentCameraBounds center={currentCameraBounds.center} size={currentCameraBounds.size}");
			_boundsMin = new Vector2(currentCameraBounds.min.x, currentCameraBounds.min.y);
			_boundsMax = new Vector2(currentCameraBounds.max.x, currentCameraBounds.max.y);
			num = _boundsMax.x - _boundsMin.x;
			num2 = _boundsMax.y - _boundsMin.y;
		}
		if (num <= 1f || num2 <= 1f)
		{
			ManualLogSource log2 = Plugin.Log;
			BepInExWarningLogInterpolatedStringHandler bepInExWarningLogInterpolatedStringHandler = new BepInExWarningLogInterpolatedStringHandler(37, 2, out isEnabled);
			if (isEnabled)
			{
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("DiveMap: invalid bounds (");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(num);
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("x");
				bepInExWarningLogInterpolatedStringHandler.AppendFormatted(num2);
				bepInExWarningLogInterpolatedStringHandler.AppendLiteral("), skipping");
			}
			log2.LogWarning(bepInExWarningLogInterpolatedStringHandler);
			return;
		}
		float x = num * 0.02f;
		float y = num2 * 0.02f;
		_boundsMin -= new Vector2(x, y);
		_boundsMax += new Vector2(x, y);
		num = _boundsMax.x - _boundsMin.x;
		num2 = _boundsMax.y - _boundsMin.y;
		_levelAspect = num / num2;
		_fullOrthoSize = num2 / 2f;
		_cameraZ = mainCam.transform.position.z;
		int num3 = (_currentTexSize = (_showBigMap ? 1024 : 256));
		_renderTexture = new RenderTexture(num3, num3, 24);
		_renderTexture.useMipMap = false;
		_renderTexture.filterMode = FilterMode.Bilinear;
		GameObject gameObject = new GameObject("DiveMapOnlyCamera");
		_mapCamera = gameObject.AddComponent<Camera>();
		_mapCamera.CopyFrom(mainCam);
		_mapCamera.rect = new Rect(0f, 0f, 1f, 1f);
		_mapCamera.tag = "Untagged";
		_mapCamera.orthographic = true;
		_mapCamera.orthographicSize = _fullOrthoSize;
		_mapCamera.targetTexture = _renderTexture;
		_mapCamera.clearFlags = CameraClearFlags.Color;
		_mapCamera.backgroundColor = new Color(0.05f, 0.08f, 0.15f, 1f);
		_mapCamera.depth = -100f;
		_mapCamera.enabled = false;
		float x2 = (_boundsMin.x + _boundsMax.x) / 2f;
		float y2 = (_boundsMin.y + _boundsMax.y) / 2f;
		_bigMapPanCenter = new Vector2(x2, y2);
		gameObject.transform.position = new Vector3(x2, y2, _cameraZ);
		_viewMin = _boundsMin;
		_viewMax = _boundsMax;
		CreateHUD();
		_scanTimer = 1f;
		Plugin.Debug($"DiveMap: created, bounds=({_boundsMin})-({_boundsMax}), aspect={_levelAspect:F2}, tex={num3}x{num3}");
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void EnsureTextureSize(int size)
	{
		if (size != _currentTexSize && !(_mapCamera == null))
		{
			if (_renderTexture != null)
			{
				_mapCamera.targetTexture = null;
				_renderTexture.Release();
				UnityEngine.Object.Destroy(_renderTexture);
			}
			_currentTexSize = size;
			_renderTexture = new RenderTexture(size, size, 24);
			_renderTexture.useMipMap = false;
			_renderTexture.filterMode = FilterMode.Bilinear;
			_mapCamera.targetTexture = _renderTexture;
			if ((UnityEngine.Object)_mapImage != null)
			{
				_mapImage.texture = _renderTexture;
			}
			Plugin.Debug($"DiveMap: texture resized to {size}x{size}");
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void HandleBigMapInput()
	{
		float y = Input.mouseScrollDelta.y;
		if (y != 0f && IsMouseOverContainer())
		{
			float bigMapZoom = _bigMapZoom;
			float num = ((y > 0f) ? 1.25f : 0.8f);
			Vector2? vector = ScreenToMapWorld(Input.mousePosition);
			_bigMapZoom = Mathf.Clamp(_bigMapZoom * num, 1f, 10f);
			if (_bigMapZoom != bigMapZoom)
			{
				_forceMapRender = true;
			}
			if (vector.HasValue)
			{
				_bigMapPanCenter = vector.Value + (_bigMapPanCenter - vector.Value) * (bigMapZoom / _bigMapZoom);
			}
			ClampPanCenter();
			if (_isDragging)
			{
				_dragStartMouse = Input.mousePosition;
				_dragStartPan = _bigMapPanCenter;
			}
		}
		if (Input.GetMouseButtonDown(2) && IsMouseOverContainer())
		{
			_isDragging = true;
			_dragStartMouse = Input.mousePosition;
			_dragStartPan = _bigMapPanCenter;
		}
		if (!_isDragging)
		{
			return;
		}
		if (Input.GetMouseButton(2))
		{
			Vector2 screenDelta = (Vector2)Input.mousePosition - _dragStartMouse;
			Vector2 vector2 = ScreenDeltaToWorldDelta(screenDelta);
			Vector2 bigMapPanCenter = _bigMapPanCenter;
			_bigMapPanCenter = _dragStartPan - vector2;
			ClampPanCenter();
			if (_bigMapPanCenter != bigMapPanCenter)
			{
				_forceMapRender = true;
			}
		}
		else
		{
			_isDragging = false;
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private bool IsMouseOverContainer()
	{
		if ((UnityEngine.Object)_mapImage == null)
		{
			return false;
		}
		Canvas canvas = _canvas;
		if (canvas == null)
		{
			return false;
		}
		Vector2 localPoint;
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(((Graphic)_mapImage).rectTransform, Input.mousePosition, canvas.worldCamera, out localPoint) && ((Graphic)_mapImage).rectTransform.rect.Contains(localPoint);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private Vector2? ScreenToMapWorld(Vector3 screenPos)
	{
		if ((UnityEngine.Object)_mapImage == null)
		{
			return null;
		}
		Canvas canvas = _canvas;
		if (canvas == null)
		{
			return null;
		}
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(((Graphic)_mapImage).rectTransform, screenPos, canvas.worldCamera, out var localPoint))
		{
			return null;
		}
		Rect rect = ((Graphic)_mapImage).rectTransform.rect;
		if (rect.width <= 0f || rect.height <= 0f)
		{
			return null;
		}
		float num = (localPoint.x - rect.xMin) / rect.width;
		float num2 = (localPoint.y - rect.yMin) / rect.height;
		Rect rect2 = (((UnityEngine.Object)_mapImage != null) ? _mapImage.uvRect : new Rect(0f, 0f, 1f, 1f));
		float num3 = rect2.x + num * rect2.width;
		float num4 = rect2.y + num2 * rect2.height;
		float num5 = Mathf.Max(_fullOrthoSize, _fullOrthoSize * _levelAspect);
		float num6 = num5 / _bigMapZoom;
		float x = _bigMapPanCenter.x + (num3 - 0.5f) * 2f * num6;
		float y = _bigMapPanCenter.y + (num4 - 0.5f) * 2f * num6;
		return new Vector2(x, y);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private Vector2 ScreenDeltaToWorldDelta(Vector2 screenDelta)
	{
		if ((UnityEngine.Object)_mapImage == null)
		{
			return Vector2.zero;
		}
		Rect rect = ((Graphic)_mapImage).rectTransform.rect;
		float width = rect.width;
		float height = rect.height;
		if (width <= 0f || height <= 0f)
		{
			return Vector2.zero;
		}
		Canvas canvas = _canvas;
		float num = ((canvas != null) ? canvas.scaleFactor : 1f);
		float num2 = screenDelta.x / num;
		float num3 = screenDelta.y / num;
		float num4 = Mathf.Max(_fullOrthoSize, _fullOrthoSize * _levelAspect) / _bigMapZoom;
		float num5 = num4 * 2f * _mapImage.uvRect.width;
		float num6 = num4 * 2f * _mapImage.uvRect.height;
		if (num5 <= 0f || num6 <= 0f)
		{
			return Vector2.zero;
		}
		return new Vector2(num2 * num5 / width, num3 * num6 / height);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ClampPanCenter()
	{
		float num = Mathf.Max(_fullOrthoSize, _fullOrthoSize * _levelAspect);
		float num2 = num / _bigMapZoom;
		float num3;
		float num4;
		if (_levelAspect >= 1f)
		{
			num3 = num2;
			num4 = num2 / _levelAspect;
		}
		else
		{
			num3 = num2 * _levelAspect;
			num4 = num2;
		}
		float num5 = _boundsMax.x - _boundsMin.x;
		float num6 = _boundsMax.y - _boundsMin.y;
		if (num3 * 2f >= num5)
		{
			_bigMapPanCenter.x = (_boundsMin.x + _boundsMax.x) / 2f;
		}
		else
		{
			_bigMapPanCenter.x = Mathf.Clamp(_bigMapPanCenter.x, _boundsMin.x + num3, _boundsMax.x - num3);
		}
		if (num4 * 2f >= num6)
		{
			_bigMapPanCenter.y = (_boundsMin.y + _boundsMax.y) / 2f;
		}
		else
		{
			_bigMapPanCenter.y = Mathf.Clamp(_bigMapPanCenter.y, _boundsMin.y + num4, _boundsMax.y - num4);
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void UpdateCamera()
	{
		if (_mapCamera == null)
		{
			return;
		}
		if (_showBigMap)
		{
			float num = Mathf.Max(_fullOrthoSize, _fullOrthoSize * _levelAspect);
			float num2 = num / _bigMapZoom;
			_mapCamera.orthographicSize = num2;
			_mapCamera.transform.position = new Vector3(_bigMapPanCenter.x, _bigMapPanCenter.y, _cameraZ);
			float num3 = num2;
			if (_levelAspect >= 1f)
			{
				_viewMin = new Vector2(_bigMapPanCenter.x - num3, _bigMapPanCenter.y - num3 / _levelAspect);
				_viewMax = new Vector2(_bigMapPanCenter.x + num3, _bigMapPanCenter.y + num3 / _levelAspect);
			}
			else
			{
				_viewMin = new Vector2(_bigMapPanCenter.x - num3 * _levelAspect, _bigMapPanCenter.y - num3);
				_viewMax = new Vector2(_bigMapPanCenter.x + num3 * _levelAspect, _bigMapPanCenter.y + num3);
			}
			return;
		}
		float value = DiveMap.MiniMapZoom.Value;
		float num4 = 45f / value;
		_mapCamera.orthographicSize = num4;
		float num5 = num4;
		Vector3 position = _mapCamera.transform.position;
		try
		{
			InGameManager val = GameInstances.Existing<InGameManager>();
			PlayerCharacter val2 = ((val != null) ? val.playerCharacter : null);
			if ((UnityEngine.Object)val2 != null)
			{
				position = ((Component)val2).transform.position;
			}
		}
		catch
		{
		}
		float num6 = Mathf.Clamp(position.x, _boundsMin.x + num5, _boundsMax.x - num5);
		float num7 = Mathf.Clamp(position.y, _boundsMin.y + num5, _boundsMax.y - num5);
		if (num5 * 2f >= _boundsMax.x - _boundsMin.x)
		{
			num6 = (_boundsMin.x + _boundsMax.x) / 2f;
		}
		if (num5 * 2f >= _boundsMax.y - _boundsMin.y)
		{
			num7 = (_boundsMin.y + _boundsMax.y) / 2f;
		}
		_mapCamera.transform.position = new Vector3(num6, num7, _cameraZ);
		_viewMin = new Vector2(num6 - num5, num7 - num5);
		_viewMax = new Vector2(num6 + num5, num7 + num5);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void CreateHUD()
	{
		_canvasGO = new GameObject("DiveMapOnlyCanvas");
		UnityEngine.Object.DontDestroyOnLoad(_canvasGO);
		Canvas canvas = (_canvas = _canvasGO.AddComponent<Canvas>());
		_canvasRect = _canvasGO.GetComponent<RectTransform>();
		_canvasVisible = true;
		_layoutValid = false;
		_forceMapRender = true;
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 9000;
		CanvasScaler val = _canvasGO.AddComponent<CanvasScaler>();
		val.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		val.referenceResolution = new Vector2(1920f, 1080f);
		val.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
		GameObject gameObject = CreateUIObject("MapContainer", _canvasGO);
		_containerRT = gameObject.GetComponent<RectTransform>();
		_borderImage = gameObject.AddComponent<Image>();
		((Graphic)_borderImage).color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
		GameObject gameObject2 = CreateUIObject("MapImage", gameObject);
		RectTransform component = gameObject2.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(2f, 2f);
		component.offsetMax = new Vector2(-2f, -2f);
		_mapImage = gameObject2.AddComponent<RawImage>();
		_mapImage.texture = _renderTexture;
		GameObject gameObject3 = CreateUIObject("MarkerPanel", gameObject);
		_markerPanel = gameObject3.GetComponent<RectTransform>();
		_markerPanel.anchorMin = Vector2.zero;
		_markerPanel.anchorMax = Vector2.one;
		_markerPanel.offsetMin = new Vector2(2f, 2f);
		_markerPanel.offsetMax = new Vector2(-2f, -2f);
		_playerMarker = CreateMarker("Player", Color.white, 20f);
		_mapFrame = new PixelMapFrame(gameObject);
		CreateLegend(gameObject);
		CreateHelpPanel(gameObject);
		_bigMapSidebarWidth = Mathf.Max(_legendPanel.GetComponent<RectTransform>().sizeDelta.x, _helpPanel.GetComponent<RectTransform>().sizeDelta.x) + 20f;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private Image CreateMarker(string name, Color color, float size, MarkerShape shape = MarkerShape.Circle)
	{
		GameObject gameObject = CreateUIObject(name, _markerPanel.gameObject);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.sizeDelta = new Vector2(size, size);
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.zero;
		component.pivot = new Vector2(0.5f, 0.5f);
		Image val = gameObject.AddComponent<Image>();
		val.sprite = GetShapeSprite(shape);
		((Graphic)val).color = color;
		val.preserveAspect = true;
		((Graphic)val).raycastTarget = false;
		return val;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ApplyEntityVisual(Image marker, MarkerShape shape, Color category, float fallbackSize, Sprite icon, bool isProp = false, MarkerOutlineKind outline = MarkerOutlineKind.Default)
	{
		bool flag = (isProp ? DiveMap.UsePropIcons.Value : DiveMap.UseGameIcons.Value) && icon != null;
		Sprite source = (flag ? icon : GetShapeSprite(shape));
		Color tint = (flag ? Color.white : category);
		float num;
		if (isProp)
		{
			num = (_showBigMap ? DiveMap.BigMapPropIconSize.Value : DiveMap.PropIconSize.Value);
		}
		else
		{
			num = (_showBigMap ? DiveMap.BigMapGameIconSize.Value : DiveMap.GameIconSize.Value);
		}
		float num2 = (_showBigMap ? MarkerSizing.BigMapScale(_bigMapZoom) : 1f);
		float size = (flag ? (num * DiveMap.MarkerScale.Value * num2) : fallbackSize);
		_markerViews.Size(marker, size);
		_highlights.Apply(marker, source, tint, outline);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ApplyLayout()
	{
		if (_containerRT == null || (UnityEngine.Object)_mapImage == null)
		{
			return;
		}
		if (_showBigMap && Time.unscaledTime >= _nextLanguageCheck)
		{
			_nextLanguageCheck = Time.unscaledTime + 0.5f;
			bool flag = I18n.IsChinese();
			if (flag != _legendLangChinese)
			{
				_legendLangChinese = flag;
				RefreshLegendTexts();
				RefreshHelpTexts();
			}
		}
		Rect rect = _canvasRect.rect;
		(bool, float, float, float, float, float, MiniMapCorner, float, float) tuple = (_showBigMap, rect.width, rect.height, _levelAspect, DiveMap.MapSize.Value, DiveMap.MapOpacity.Value, DiveMap.MiniMapPosition.Value, DiveMap.MiniMapOffsetX.Value, DiveMap.MiniMapOffsetY.Value);
		if (_layoutValid && _layoutState.Equals(tuple))
		{
			return;
		}
		_layoutState = tuple;
		_layoutValid = false;
		_forceMapRender = true;
		bool flag2 = _showBigMap != _lastBigMap;
		float value = DiveMap.MapOpacity.Value;
		if (_showBigMap)
		{
			_containerRT.anchorMin = new Vector2(0.5f, 0.5f);
			_containerRT.anchorMax = new Vector2(0.5f, 0.5f);
			_containerRT.pivot = new Vector2(0.5f, 0.5f);
			RectTransform canvasRect = _canvasRect;
			float width = canvasRect.rect.width;
			float height = canvasRect.rect.height;
			float num = Mathf.Max(1f, width * 0.96f - _bigMapSidebarWidth - 28f);
			float num2 = height * 0.9f;
			float num3 = num2 * _levelAspect;
			if (num3 > num)
			{
				num3 = num;
				num2 = num3 / _levelAspect;
			}
			_containerRT.sizeDelta = new Vector2(num3, num2);
			_containerRT.anchoredPosition = new Vector2((0f - _bigMapSidebarWidth) / 2f, 0f);
			if (_levelAspect >= 1f)
			{
				_mapImage.uvRect = new Rect(0f, (1f - 1f / _levelAspect) / 2f, 1f, 1f / _levelAspect);
			}
			else
			{
				_mapImage.uvRect = new Rect((1f - _levelAspect) / 2f, 0f, _levelAspect, 1f);
			}
			((Graphic)_mapImage).color = new Color(1f, 1f, 1f, Mathf.Max(value, 0.9f));
			((Graphic)_borderImage).color = new Color(0.05f, 0.05f, 0.1f, 0.95f);
			if (_legendPanel != null)
			{
				_legendPanel.SetActive(value: true);
			}
			if (_helpPanel != null)
			{
				_helpPanel.SetActive(value: true);
			}
			if (flag2)
			{
				EnsureTextureSize(1024);
				SetMarkerSizes(28f, 12f, 8f);
				RefreshLegendIcons();
			}
		}
		else
		{
			if (_legendPanel != null)
			{
				_legendPanel.SetActive(value: false);
			}
			if (_helpPanel != null)
			{
				_helpPanel.SetActive(value: false);
			}
			if (!DiveMap.MiniMapEnabled.Value)
			{
				SetCanvasVisible(visible: false);
				return;
			}
			float num4;
			float num5;
			switch (DiveMap.MiniMapPosition.Value)
			{
			case MiniMapCorner.TopLeft:
				num4 = 0f;
				num5 = 1f;
				break;
			case MiniMapCorner.BottomRight:
				num4 = 1f;
				num5 = 0f;
				break;
			case MiniMapCorner.BottomLeft:
				num4 = 0f;
				num5 = 0f;
				break;
			default:
				num4 = 1f;
				num5 = 1f;
				break;
			}
			_containerRT.anchorMin = new Vector2(num4, num5);
			_containerRT.anchorMax = new Vector2(num4, num5);
			_containerRT.pivot = new Vector2(num4, num5);
			RectTransform canvasRect2 = _canvasRect;
			float num6 = canvasRect2.rect.height * DiveMap.MapSize.Value;
			_containerRT.sizeDelta = new Vector2(num6, num6);
			float x = DiveMap.MiniMapOffsetX.Value * (float)((!(num4 >= 0.5f)) ? 1 : (-1));
			float y = DiveMap.MiniMapOffsetY.Value * (float)((!(num5 >= 0.5f)) ? 1 : (-1));
			_containerRT.anchoredPosition = new Vector2(x, y);
			_mapImage.uvRect = new Rect(0f, 0f, 1f, 1f);
			((Graphic)_mapImage).color = new Color(1f, 1f, 1f, value);
			((Graphic)_borderImage).color = new Color(0.1f, 0.1f, 0.15f, 0.9f);
			if (flag2)
			{
				EnsureTextureSize(256);
				SetMarkerSizes(20f, 10f, 7f);
			}
		}
		_lastBigMap = _showBigMap;
		_layoutValid = true;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void SetMarkerSizes(float player, float escape, float entity)
	{
		float value = DiveMap.MarkerScale.Value;
		float size = player * value;
		float size2 = escape * value;
		float size3 = entity * value;
		if ((UnityEngine.Object)_playerMarker != null)
		{
			_markerViews.Size(_playerMarker, size);
		}
		if (_escapeMarkers != null)
		{
			foreach (Image escapeMarker in _escapeMarkers)
			{
				_markerViews.Size(escapeMarker, size2);
			}
		}
		if (_entityMarkers == null)
		{
			return;
		}
		foreach (Image entityMarker in _entityMarkers)
		{
			_markerViews.Size(entityMarker, size3);
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void UpdatePlayerMarker()
	{
		if ((UnityEngine.Object)_playerMarker == null || _markerPanel == null)
		{
			return;
		}
		try
		{
			InGameManager val = GameInstances.Existing<InGameManager>();
			PlayerCharacter val2 = ((val != null) ? val.playerCharacter : null);
			if (!((UnityEngine.Object)val2 == null))
			{
				float num = (_showBigMap ? MarkerSizing.BigMapScale(_bigMapZoom) : (DiveMap.MiniMapZoom.Value / 3f));
				float size = (_showBigMap ? 28f : 20f) * DiveMap.MarkerScale.Value * num;
				_markerViews.Size(_playerMarker, size);
				Sprite sprite = _propIcons.Get(PropIconKind.Player);
				_highlights.Apply(_playerMarker, (sprite != null) ? sprite : GetShapeSprite(MarkerShape.Circle), Color.white);
				bool value = SetMarkerPosition(_playerMarker, ((Component)val2).transform.position);
				_markerViews.Active(_playerMarker, value);
			}
		}
		catch
		{
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshEscapePoints()
	{
		if (!Compatibility.Escape.Available || !DiveMap.ShowEscapePods.Value || Time.unscaledTime < _nextEscapeScan)
		{
			return;
		}
		_nextEscapeScan = Time.unscaledTime + 5f;
		_escapeScratch.Clear();
		try
		{
			QueryEscapePoints();
			List<Vector3> escapePosCache = _escapePosCache;
			_escapePosCache = _escapeScratch;
			_escapeScratch = escapePosCache;
		}
		catch (Exception error)
		{
			Compatibility.Escape.Report(error, Time.unscaledTime);
			if (!Compatibility.Escape.Available)
			{
				_escapePosCache.Clear();
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void QueryEscapePoints()
	{
		EscapePodZone[] array = UnityEngine.Object.FindObjectsByType<EscapePodZone>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (EscapePodZone val in array)
		{
			if ((UnityEngine.Object)val != null)
			{
				_escapeScratch.Add(((Component)val).transform.position);
			}
		}
		EscapeMirror[] array2 = UnityEngine.Object.FindObjectsByType<EscapeMirror>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
		foreach (EscapeMirror val2 in array2)
		{
			if ((UnityEngine.Object)val2 != null)
			{
				_escapeScratch.Add(((Component)val2).transform.position);
			}
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanEntities()
	{
		EnsureLists();
		RefreshEscapePoints();
		_staticCache.Clear();
		ScanCategory(Compatibility.Entrances, _staticCache, ScanEntrances);
		if (DiveMap.ShowChests.Value)
		{
			ScanCategory(Compatibility.Chests, _staticCache, ScanChests);
		}
		_fishCache.Clear();
		if (DiveMap.ShowFish.Value || DiveMap.ShowAggressiveFish.Value || DiveMap.ShowCatchableFish.Value)
		{
			ScanCategory(Compatibility.Fish, _fishCache, ScanFish);
		}
		else
		{
			_distantFishDiscovery.Reset();
		}
		_oreCache.Clear();
		if (DiveMap.ShowOres.Value)
		{
			ScanCategory(Compatibility.Ores, _oreCache, ScanOres);
			ScanCategory(Compatibility.Mining, _oreCache, ScanMining);
		}
		_cachedEntityCount = _staticCache.Count + _fishCache.Count + _oreCache.Count;
		if (DiveMap.IsDebug)
		{
			Plugin.Debug($"[DiveMap] scan: static={_staticCache.Count} fish={_fishCache.Count} ores={_oreCache.Count}");
		}
	}

	private static void ScanCategory<T>(FeatureCompatibility feature, List<T> cache, Action scan)
	{
		if (!feature.Available)
		{
			return;
		}
		int count = cache.Count;
		try
		{
			scan();
		}
		catch (Exception error)
		{
			cache.RemoveRange(count, cache.Count - count);
			feature.Report(error, Time.unscaledTime);
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanEntrances()
	{
		foreach (Vector2 item in _regionEntrances.Collect())
		{
			_staticCache.Add((item, RegionEntrances.Color, MarkerShape.Diamond, PropIconKind.RegionEntrance));
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanChests()
	{
		int num = 0;
		bool flag = DiveMap.IsDebug && !_chestDebugDone;
		foreach (InstanceItemChest item2 in TrackedEntities<InstanceItemChest>.All)
		{
			if ((UnityEngine.Object)item2 == null)
			{
				continue;
			}
			if (!((Component)item2).gameObject.activeInHierarchy)
			{
				num++;
				if (flag)
				{
					Plugin.Debug("[DiveMap] chest: " + ((Component)item2).gameObject.name + " SKIP(inactive)");
				}
				continue;
			}
			bool flag2 = false;
			try
			{
				flag2 = item2.IsOpen;
			}
			catch
			{
				num++;
				continue;
			}
			if (flag2)
			{
				num++;
				if (flag)
				{
					Plugin.Debug("[DiveMap] chest: " + ((Component)item2).gameObject.name + " SKIP(IsOpen)");
				}
				continue;
			}
			Vector3 position = ((Component)item2).transform.position;
			if (!(position == Vector3.zero))
			{
				string arg = ((Component)item2).gameObject.name;
				bool isWeapon = false;
				try
				{
					isWeapon = item2.IsWeaponChest;
				}
				catch
				{
				}
				PropIconKind propIconKind = PropIconClassifier.ChestKind(arg, isWeapon);
				bool flag3 = propIconKind == PropIconKind.Oxygen;
				bool flag4 = propIconKind == PropIconKind.Seasoning;
				Color item;
				if (flag3)
				{
					item = new Color(0.2f, 0.85f, 1f);
				}
				else
				{
					item = (flag4 ? new Color(0.85f, 0.2f, 0.6f) : new Color(1f, 0.6f, 0.2f));
				}
				if (flag)
				{
					Plugin.Debug($"[DiveMap] chest: {arg} IsOpen={flag2} pos={position}");
				}
				_staticCache.Add((position, item, MarkerShape.Square, propIconKind));
			}
		}
		if (flag)
		{
			_chestDebugDone = true;
			Plugin.Debug($"[DiveMap] chest: skipped={num}");
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanFish()
	{
		int num = 0;
		bool value = DiveMap.ShowFish.Value;
		bool value2 = DiveMap.ShowAggressiveFish.Value;
		bool value3 = DiveMap.ShowCatchableFish.Value;
		if (Compatibility.DistantFish.Available)
		{
			try
			{
				RefreshDistantFish();
			}
			catch (Exception error)
			{
				Compatibility.DistantFish.Report(error, Time.unscaledTime);
			}
		}
		bool isDebug = DiveMap.IsDebug;
		bool value4 = DiveMap.ShowDistantFish.Value;
		foreach (FishInteractionBody item5 in TrackedEntities<FishInteractionBody>.All)
		{
			if ((UnityEngine.Object)item5 == null)
			{
				continue;
			}
			bool activeInHierarchy = ((Component)item5).gameObject.activeInHierarchy;
			bool isEnabled = true;
			try
			{
				isEnabled = item5.IsEnableInteraction;
			}
			catch
			{
			}
			if (!FishMarkerVisibility.ShouldShow(item5, value4))
			{
				num++;
				continue;
			}
			Vector3 position = ((Component)item5).transform.position;
			if (position == Vector3.zero)
			{
				continue;
			}
			int aggressionType = GetAggressionType(item5);
			bool flag = (UnityEngine.Object)((Component)item5).GetComponent<AwayFromTarget>() != null;
			bool flag2 = ((aggressionType < 0) ? (!flag) : (aggressionType switch
			{
				3 => !flag,
				2 => true,
				_ => false,
			}));
			bool flag3 = FishMarkerClassifier.UsesCatchNet(item5, (aggressionType == 3) & flag);
			if (flag3)
			{
				flag2 = false;
			}
			if (flag2 && !value2)
			{
				num++;
				continue;
			}
			if (flag3 && !value3)
			{
				num++;
				continue;
			}
			if (!flag2 && !flag3 && !value)
			{
				num++;
				continue;
			}
			Color color;
			if (flag2)
			{
				color = new Color(1f, 0.3f, 0.2f);
			}
			else
			{
				color = (flag3 ? new Color(0.4f, 1f, 0.4f) : new Color(0.3f, 0.6f, 1f));
			}
			MarkerShape item = (flag2 ? MarkerShape.Triangle : MarkerShape.Circle);
			if (isDebug && _fishDebugLogged.Add(((Component)item5).gameObject.name))
			{
				LogFishDebug(item5, flag2, activeInHierarchy, isEnabled);
			}
			List<(Transform tr, Vector3 lastPos, Color color, MarkerShape shape, Sprite icon, MarkerOutlineKind outline)> fishCache = _fishCache;
			Transform item2 = ((Component)item5).transform;
			Color item3 = color;
			Sprite item4;
			if (flag3)
			{
				item4 = _propIcons.Get(PropIconKind.CatchNet);
			}
			else
			{
				item4 = (DiveMap.UseGameIcons.Value ? _gameIcons.ForFish(item5) : null);
			}
			fishCache.Add((item2, position, item3, item, item4, flag3 ? MarkerOutlineKind.CatchNet : (flag2 ? MarkerOutlineKind.Aggressive : MarkerOutlineKind.Default)));
		}
		if (!DiveMap.ShowDistantFish.Value || !(Time.unscaledTime >= _nextDistantStatusLog))
		{
			return;
		}
		_nextDistantStatusLog = Time.unscaledTime + 15f;
		int num2 = 0;
		int num3 = 0;
		foreach (var item6 in _fishCache)
		{
			try
			{
				if (item6.tr != null && item6.tr.gameObject.activeInHierarchy)
				{
					num2++;
				}
				else
				{
					num3++;
				}
			}
			catch
			{
			}
		}
		ManualLogSource log = Plugin.Log;
		BepInExInfoLogInterpolatedStringHandler bepInExInfoLogInterpolatedStringHandler = new BepInExInfoLogInterpolatedStringHandler(63, 4, out var isEnabled2);
		if (isEnabled2)
		{
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral("[DistantFish] enabled=true registry=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(TrackedEntities<FishInteractionBody>.All.Count);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" nearby=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(num2);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" distant=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(num3);
			bepInExInfoLogInterpolatedStringHandler.AppendLiteral(" filtered=");
			bepInExInfoLogInterpolatedStringHandler.AppendFormatted(num);
		}
		log.LogInfo(bepInExInfoLogInterpolatedStringHandler);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshDistantFish()
	{
		_distantFishDiscovery.Refresh(TrackedEntities<FishInteractionBody>.All, DiveMap.ShowDistantFish.Value, Time.unscaledTime);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanOres()
	{
		Color item = new Color(1f, 0.5f, 0.9f);
		foreach (BreakableLootObject item2 in TrackedEntities<BreakableLootObject>.All)
		{
			if ((UnityEngine.Object)item2 == null)
			{
				continue;
			}
			try
			{
				if (item2.IsDead())
				{
					continue;
				}
			}
			catch
			{
				continue;
			}
			Vector3 position = ((Component)item2).transform.position;
			if (!(position == Vector3.zero))
			{
				_oreCache.Add((position, item, MarkerShape.Diamond, DiveMap.UseGameIcons.Value ? _gameIcons.ForOre(item2) : null));
			}
		}
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void ScanMining()
	{
		Color item = new Color(1f, 0.5f, 0.9f);
		foreach (InteractionGimmick_Mining item2 in TrackedEntities<InteractionGimmick_Mining>.All)
		{
			if ((UnityEngine.Object)item2 == null)
			{
				continue;
			}
			try
			{
				if (GameObjectStateReader.MiningCleared(item2))
				{
					continue;
				}
			}
			catch
			{
				continue;
			}
			Vector3 position = ((Component)item2).transform.position;
			if (!(position == Vector3.zero))
			{
				_oreCache.Add((position, item, MarkerShape.Diamond, DiveMap.UseGameIcons.Value ? _gameIcons.ForMiningNode(item2) : null));
			}
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void UpdateMarkerPositions()
	{
		EnsureLists();
		float num = (_showBigMap ? MarkerSizing.BigMapScale(_bigMapZoom) : (DiveMap.MiniMapZoom.Value / 3f));
		float fallbackSize = (_showBigMap ? 12f : 10f) * DiveMap.MarkerScale.Value * num;
		int num2 = 0;
		if (DiveMap.ShowEscapePods.Value)
		{
			int count = _escapePosCache.Count;
			for (int i = 0; i < count; i++)
			{
				if (num2 >= 50)
				{
					break;
				}
				if (TryGetMarkerPosition(_escapePosCache[i], out var position))
				{
					Image pooledMarker = GetPooledMarker(_escapeMarkers, num2++, "Escape_");
					_markerViews.Position(pooledMarker, position);
					ApplyEntityVisual(pooledMarker, MarkerShape.Diamond, new Color(0.2f, 0.9f, 0.3f), fallbackSize, DiveMap.UsePropIcons.Value ? _propIcons.Get(PropIconKind.Escape) : null, isProp: true);
					_markerViews.Active(pooledMarker, value: true);
				}
			}
		}
		for (int j = num2; j < _prevEscapeIdx; j++)
		{
			_markerViews.Active(_escapeMarkers[j], value: false);
		}
		_prevEscapeIdx = num2;
		float num3 = DiveMap.MarkerScale.Value * num;
		float num4 = (_showBigMap ? 8f : 7f) * num3;
		int num5 = 0;
		for (int k = 0; k < _staticCache.Count; k++)
		{
			if (num5 >= 1000)
			{
				break;
			}
			if (TryGetMarkerPosition(_staticCache[k].pos, out var position2))
			{
				Image pooledMarker2 = GetPooledMarker(_entityMarkers, num5++, "Entity_");
				_markerViews.Position(pooledMarker2, position2);
				ApplyEntityVisual(pooledMarker2, _staticCache[k].shape, _staticCache[k].color, num4, DiveMap.UsePropIcons.Value ? _propIcons.Get(_staticCache[k].kind) : null, isProp: true);
				_markerViews.Active(pooledMarker2, value: true);
			}
		}
		bool value = DiveMap.ShowDistantFish.Value;
		for (int l = 0; l < _fishCache.Count; l++)
		{
			if (num5 >= 1000)
			{
				break;
			}
			try
			{
				(Transform, Vector3, Color, MarkerShape, Sprite, MarkerOutlineKind) tuple = _fishCache[l];
				if (tuple.Item1 == null)
				{
					continue;
				}
				bool activeInHierarchy = tuple.Item1.gameObject.activeInHierarchy;
				if (activeInHierarchy || value)
				{
					Vector3 worldPos = (activeInHierarchy ? tuple.Item1.position : tuple.Item2);
					if (TryGetMarkerPosition(worldPos, out var position3))
					{
						Image pooledMarker3 = GetPooledMarker(_entityMarkers, num5++, "Entity_");
						_markerViews.Position(pooledMarker3, position3);
						ApplyEntityVisual(pooledMarker3, tuple.Item4, tuple.Item3, num4, tuple.Item5, isProp: false, tuple.Item6);
						_markerViews.Active(pooledMarker3, value: true);
					}
				}
			}
			catch
			{
			}
		}
		float fallbackSize2 = num4 * 1.4f;
		for (int m = 0; m < _oreCache.Count; m++)
		{
			if (num5 >= 1000)
			{
				break;
			}
			if (TryGetMarkerPosition(_oreCache[m].pos, out var position4))
			{
				Image pooledMarker4 = GetPooledMarker(_entityMarkers, num5++, "Entity_");
				_markerViews.Position(pooledMarker4, position4);
				ApplyEntityVisual(pooledMarker4, _oreCache[m].shape, _oreCache[m].color, fallbackSize2, _oreCache[m].icon);
				_markerViews.Active(pooledMarker4, value: true);
			}
		}
		for (int n = num5; n < _prevEntityIdx; n++)
		{
			_markerViews.Active(_entityMarkers[n], value: false);
		}
		_prevEntityIdx = num5;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private Image GetPooledMarker(List<Image> pool, int index, string prefix)
	{
		if (index == pool.Count)
		{
			pool.Add(CreateMarker(prefix + index, Color.white, 7f));
		}
		return pool[index];
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private bool SetMarkerPosition(Image marker, Vector3 worldPos)
	{
		if (!TryGetMarkerPosition(worldPos, out var position))
		{
			return false;
		}
		_markerViews.Position(marker, position);
		return true;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private bool TryGetMarkerPosition(Vector3 worldPos, out Vector2 position)
	{
		position = Vector2.zero;
		float num = _viewMax.x - _viewMin.x;
		float num2 = _viewMax.y - _viewMin.y;
		if (num <= 0f || num2 <= 0f)
		{
			return false;
		}
		float num3 = (worldPos.x - _viewMin.x) / num;
		float num4 = (worldPos.y - _viewMin.y) / num2;
		if (num3 < 0f || num3 > 1f || num4 < 0f || num4 > 1f)
		{
			return false;
		}
		position = new Vector2(num3 * _markerPanelSize.x, num4 * _markerPanelSize.y);
		return true;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static bool IsMermanVillageLoaded()
	{
		try
		{
			int sceneCount = SceneManager.sceneCount;
			for (int i = 0; i < sceneCount; i++)
			{
				Scene sceneAt;
				try
				{
					sceneAt = SceneManager.GetSceneAt(i);
				}
				catch
				{
					continue;
				}
				if (!sceneAt.IsValid() || !sceneAt.isLoaded)
				{
					continue;
				}
				string text = sceneAt.name;
				if (!string.IsNullOrEmpty(text))
				{
					if (text.IndexOf("MermanVillage", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						return true;
					}
					if (text.StartsWith("MV_", StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
			}
		}
		catch
		{
		}
		return false;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void Cleanup()
	{
		EnsureLists();
		if (_mapCamera != null)
		{
			_mapCamera.targetTexture = null;
			UnityEngine.Object.Destroy(_mapCamera.gameObject);
			_mapCamera = null;
		}
		if (_renderTexture != null)
		{
			_renderTexture.Release();
			UnityEngine.Object.Destroy(_renderTexture);
			_renderTexture = null;
		}
		if (_canvasGO != null)
		{
			UnityEngine.Object.Destroy(_canvasGO);
			_canvasGO = null;
		}
		_canvas = null;
		_canvasRect = null;
		_canvasVisible = false;
		_layoutValid = false;
		_nextLanguageCheck = 0f;
		_nextSetupAttempt = 0f;
		_renderScheduler.Reset();
		_forceMapRender = true;
		_markerViews.Clear();
		_mapImage = null;
		_borderImage = null;
		_mapFrame?.Clear();
		_mapFrame = null;
		_containerRT = null;
		_markerPanel = null;
		_entranceTooltip = null;
		_legendPanel = null;
		_helpPanel = null;
		_legendTexts?.Clear();
		_legendIcons.Clear();
		_helpTexts?.Clear();
		_legendLangChinese = true;
		_playerMarker = null;
		_escapeMarkers.Clear();
		_entityMarkers.Clear();
		_highlights.Clear();
		_propIcons.Clear();
		_gameIcons.Clear();
		_distantFishDiscovery.Reset();
		_nextDistantStatusLog = float.NegativeInfinity;
		_escapePosCache.Clear();
		_staticCache.Clear();
		_regionEntrances.Clear();
		_fishCache.Clear();
		_oreCache.Clear();
		_nightOverlayRenderers.Clear();
		_nextEscapeScan = float.NegativeInfinity;
		_escapeScratch.Clear();
		_nightOverlayScanned = false;
		_fishDebugLogged?.Clear();
		_chestDebugDone = false;
		_cachedEntityCount = 0;
		_showBigMap = false;
		_lastBigMap = false;
		_bigMapZoom = 1f;
		_isDragging = false;
		_currentTexSize = 0;
		_scanTimer = 0f;
		_prevEscapeIdx = 0;
		_prevEntityIdx = 0;
	}

	private void OnDestroy()
	{
		Cleanup();
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static int GetAggressionType(FishInteractionBody fish)
	{

		try
		{
			SABaseFishSystem val = FishOwnerReader.Get(fish);
			if ((UnityEngine.Object)val == null)
			{
				val = ((Component)fish).GetComponentInParent<SABaseFishSystem>();
			}
			if ((UnityEngine.Object)val == null)
			{
				val = ((Component)fish).GetComponentInChildren<SABaseFishSystem>(true);
			}
			return (!((UnityEngine.Object)val != null) || !((UnityEngine.Object)val.FishAIData != null)) ? (-1) : ((int)val.FishAIData.AggressionType);
		}
		catch
		{
		}
		return -1;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static string AggrTypeName(int val)
	{
		return val switch
		{
			0 => "None",
			1 => "OnlyRun",
			2 => "Attack",
			3 => "Custom",
			4 => "Neutral",
			5 => "OnlyMoveWaypoint",
			_ => $"Unknown({val})",
		};
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static string GetInteractionTypeName(FishInteractionBody fish)
	{

		try
		{
			return $"{fish.InteractionType}({(int)fish.InteractionType})";
		}
		catch
		{
			return "?";
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static void LogFishDebug(FishInteractionBody fish, bool aggressive, bool active, bool isEnabled)
	{
		try
		{
			string text = ((Component)fish).gameObject.name;
			bool flag = (UnityEngine.Object)((Component)fish).GetComponent<AwayFromTarget>() != null;
			int aggressionType = GetAggressionType(fish);
			string interactionTypeName = GetInteractionTypeName(fish);
			Plugin.Debug($"[DiveMap] fish: {text} | AggrType={AggrTypeName(aggressionType)} AFT={flag} InterType={interactionTypeName} active={active} isEnabled={isEnabled} → aggressive={aggressive}");
		}
		catch (Exception ex)
		{
			Plugin.Debug("[DiveMap] fish: " + (((Component)fish)?.gameObject?.name ?? "?") + " debug error: " + ex.Message);
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void CreateLegend(GameObject container)
	{
		EnsureLists();
		_legendTexts.Clear();
		_legendIcons.Clear();
		_legendPanel = CreateUIObject("Legend", container);
		RectTransform component = _legendPanel.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(1f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 0.5f);
		CreateSidebarBackground(_legendPanel);
		string[] array = new string[11]
		{
			"Player", "Escape Point", "Region Entrance", "Aggressive Fish", "Normal Fish", "Catch-net creatures", "Chest", "Weapon Chest", "O2 Chest", "Seasoning Pot",
			"Ore"
		};
		float num = 24f + (float)array.Length * 26f;
		component.sizeDelta = new Vector2(208f, num);
		component.anchoredPosition = new Vector2(20f, 0f);
		for (int i = 0; i < array.Length; i++)
		{
			float y = num - 12f - 26f * ((float)i + 0.5f);
			GameObject gameObject = CreateUIObject("LegendIcon_" + i, _legendPanel);
			RectTransform component2 = gameObject.GetComponent<RectTransform>();
			anchorMin = (component2.anchorMax = Vector2.zero);
			component2.anchorMin = anchorMin;
			component2.pivot = new Vector2(0.5f, 0.5f);
			component2.sizeDelta = new Vector2(22f, 22f);
			component2.anchoredPosition = new Vector2(25f, y);
			Image val = gameObject.AddComponent<Image>();
			val.preserveAspect = true;
			((Graphic)val).raycastTarget = false;
			_legendIcons.Add(array[i], val);
			Text item = CreateSidebarText(_legendPanel, "LegendText_" + i, new Vector2(46f, y), new Vector2(148f, 26f), I18n.T(array[i]), new Color(0.91f, 0.95f, 0.96f));
			_legendTexts.Add((item, array[i]));
		}
		try { _mapFrame.AddSidebar(_legendPanel); } catch (System.Exception ex) { Plugin.Log.LogWarning(ex.Message); }
		_legendPanel.SetActive(value: false);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshLegendIcons()
	{
		foreach (KeyValuePair<string, Image> legendIcon in _legendIcons)
		{
			Image value = legendIcon.Value;
			if ((UnityEngine.Object)value == null)
			{
				continue;
			}
			string key = legendIcon.Key;
			Sprite sprite = null;
			MarkerOutlineKind kind = MarkerOutlineKind.Default;
			Color color = Color.white;
			MarkerShape markerShape = MarkerShape.Square;
			switch (key)
			{
			case "Player":
				sprite = _propIcons.Get(PropIconKind.Player);
				markerShape = MarkerShape.Circle;
				break;
			case "Region Entrance":
				if (DiveMap.UsePropIcons.Value)
				{
					sprite = _propIcons.Get(PropIconKind.RegionEntrance);
				}
				markerShape = MarkerShape.Diamond;
				color = RegionEntrances.Color;
				break;
			case "Aggressive Fish":
				if (DiveMap.UseGameIcons.Value)
				{
					sprite = _gameIcons.ForLegend("Whitetip_Reefshark_Thumbnail");
				}
				kind = MarkerOutlineKind.Aggressive;
				color = new Color(1f, 0.3f, 0.2f);
				markerShape = MarkerShape.Triangle;
				break;
			case "Normal Fish":
				if (DiveMap.UseGameIcons.Value)
				{
					sprite = _gameIcons.ForLegend("Bluetang_Thumbnail");
				}
				color = new Color(0.3f, 0.6f, 1f);
				markerShape = MarkerShape.Circle;
				break;
			case "Catch-net creatures":
				if (DiveMap.UseGameIcons.Value)
				{
					sprite = _propIcons.Get(PropIconKind.CatchNet);
				}
				kind = MarkerOutlineKind.CatchNet;
				color = new Color(0.4f, 1f, 0.4f);
				markerShape = MarkerShape.Circle;
				break;
			case "Ore":
				if (DiveMap.UseGameIcons.Value)
				{
					sprite = _gameIcons.ForLegend("Mat_Copper_Thumbnail");
				}
				color = new Color(1f, 0.5f, 0.9f);
				markerShape = MarkerShape.Diamond;
				break;
			default:
			{
				PropIconKind kind2 = key switch
				{
					"Escape Point" => PropIconKind.Escape,
					"Weapon Chest" => PropIconKind.Weapon,
					"O2 Chest" => PropIconKind.Oxygen,
					"Seasoning Pot" => PropIconKind.Seasoning,
					_ => PropIconKind.Chest,
				};
				if (DiveMap.UsePropIcons.Value)
				{
					sprite = _propIcons.Get(kind2);
				}
				markerShape = ((key == "Escape Point") ? MarkerShape.Diamond : MarkerShape.Square);
				color = key switch
				{
					"Seasoning Pot" => new Color(0.85f, 0.2f, 0.6f),
					"O2 Chest" => new Color(0.2f, 0.85f, 1f),
					"Escape Point" => new Color(0.2f, 0.9f, 0.3f),
					_ => new Color(1f, 0.6f, 0.2f),
				};
				break;
			}
			}
			_highlights.Apply(value, (sprite != null) ? sprite : GetShapeSprite(markerShape), (sprite != null) ? Color.white : color, kind);
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshLegendTexts()
	{
		if (_legendTexts == null)
		{
			return;
		}
		foreach (var (val, key) in _legendTexts)
		{
			if ((UnityEngine.Object)val != null)
			{
				val.text = I18n.T(key);
			}
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void CreateHelpPanel(GameObject container)
	{
		EnsureLists();
		_helpTexts.Clear();
		_helpPanel = CreateUIObject("HelpPanel", container);
		RectTransform component = _helpPanel.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = new Vector2(1f, 0.5f));
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 0.5f);
		CreateSidebarBackground(_helpPanel);
		(string, string)[] array = new (string, string)[3]
		{
			("Mouse wheel", "Zoom map"),
			("Hold MMB", "Drag map"),
			(null, "Close map")
		};
		float num = 24f + (float)array.Length * 24f;
		component.sizeDelta = new Vector2(208f, num);
		float y = _legendPanel.GetComponent<RectTransform>().sizeDelta.y;
		component.anchoredPosition = new Vector2(20f, y / 2f + 12f + num / 2f);
		for (int i = 0; i < array.Length; i++)
		{
			float y2 = num - 12f - 24f * ((float)i + 0.5f);
			string value;
			if (array[i].Item1 != null)
			{
				value = I18n.T(array[i].Item1);
			}
			else
			{
				value = ((DiveMap.ToggleKey.Value == KeyCode.Escape) ? "Esc" : $"{DiveMap.ToggleKey.Value} / Esc");
			}
			Text item = CreateSidebarText(_helpPanel, "HelpKey_" + i, new Vector2(14f, y2), new Vector2(84f, 24f), value, new Color(0.7f, 0.86f, 0.94f));
			if (array[i].Item1 != null)
			{
				_helpTexts.Add((item, array[i].Item1));
			}
			Text item2 = CreateSidebarText(_helpPanel, "HelpAction_" + i, new Vector2(106f, y2), new Vector2(88f, 24f), I18n.T(array[i].Item2), new Color(0.91f, 0.95f, 0.96f));
			_helpTexts.Add((item2, array[i].Item2));
		}
		try { _mapFrame.AddSidebar(_helpPanel); } catch (System.Exception ex) { Plugin.Log.LogWarning(ex.Message); }
		_helpPanel.SetActive(value: false);
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static void CreateSidebarBackground(GameObject panel)
	{
		GameObject gameObject = CreateUIObject("InsetBackground", panel);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = new Vector2(6f, 6f);
		component.offsetMax = new Vector2(-6f, -6f);
		Image val = gameObject.AddComponent<Image>();
		((Graphic)val).color = new Color(0.035f, 0.105f, 0.16f, 0.92f);
		((Graphic)val).raycastTarget = false;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static Text CreateSidebarText(GameObject parent, string name, Vector2 position, Vector2 size, string value, Color color)
	{
		GameObject gameObject = CreateUIObject(name, parent);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		Vector2 anchorMin = (component.anchorMax = Vector2.zero);
		component.anchorMin = anchorMin;
		component.pivot = new Vector2(0f, 0.5f);
		component.anchoredPosition = position;
		component.sizeDelta = size;
		Text val = gameObject.AddComponent<Text>();
		val.font = DaveDiverMapOnly.Helpers.HudFont.Current;
		val.fontSize = 12;
		((Graphic)val).color = color;
		val.text = value;
		val.alignment = TextAnchor.MiddleLeft;
		((Graphic)val).raycastTarget = false;
		return val;
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private void RefreshHelpTexts()
	{
		if (_helpTexts == null)
		{
			return;
		}
		foreach (var (val, key) in _helpTexts)
		{
			if ((UnityEngine.Object)val != null)
			{
				val.text = I18n.T(key);
			}
		}
	}

	[Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
	private static GameObject CreateUIObject(string name, GameObject parent)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.AddComponent<RectTransform>();
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		return gameObject;
	}
}
