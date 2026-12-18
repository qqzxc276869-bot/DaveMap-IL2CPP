using System;
using System.IO;
using System.Reflection;
using BepInEx.Core.Logging.Interpolation;
using BepInEx.Logging;

namespace DaveDiverMapOnly.Helpers;

internal sealed class FeatureCompatibility
{
	private const float LogInterval = 5f;

	private float _nextLog = float.NegativeInfinity;

	internal string Name { get; }

	internal bool Available { get; private set; } = true;

	internal FeatureCompatibility(string name)
	{
		Name = name;
	}

	internal void Start(Action initialize)
	{
		if (!Available)
		{
			return;
		}
		try
		{
			initialize();
		}
		catch (Exception error)
		{
			Disable(error);
		}
	}

	internal void Disable(Exception error)
	{
		if (Available)
		{
			Available = false;
			ManualLogSource log = Plugin.Log;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(27, 2, out var isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("[Compatibility/");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(Name);
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("] Disabled: ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(error);
			}
			log.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
	}

	internal void Report(Exception error, float now)
	{
		if (!Available)
		{
			return;
		}
		if (IsInterfaceFailure(error))
		{
			Disable(error);
		}
		else if (!(now < _nextLog))
		{
			_nextLog = now + 5f;
			ManualLogSource log = Plugin.Log;
			BepInExErrorLogInterpolatedStringHandler bepInExErrorLogInterpolatedStringHandler = new BepInExErrorLogInterpolatedStringHandler(17, 2, out var isEnabled);
			if (isEnabled)
			{
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("[Compatibility/");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(Name);
				bepInExErrorLogInterpolatedStringHandler.AppendLiteral("] ");
				bepInExErrorLogInterpolatedStringHandler.AppendFormatted(error);
			}
			log.LogError(bepInExErrorLogInterpolatedStringHandler);
		}
	}

	internal static bool IsInterfaceFailure(Exception error)
	{
		for (Exception ex = error; ex != null; ex = ex.InnerException)
		{
			if (ex is TypeLoadException || ex is MissingMemberException || ex is ReflectionTypeLoadException || ex is FileNotFoundException || ex is FileLoadException || ex is BadImageFormatException || ex is InvalidProgramException || ex is AmbiguousMatchException)
			{
				return true;
			}
		}
		return false;
	}
}
