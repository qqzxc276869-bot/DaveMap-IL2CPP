namespace DaveDiverMapOnly.Helpers;

internal static class Compatibility
{
	internal static readonly FeatureCompatibility Map = new FeatureCompatibility("Dive map");

	internal static readonly FeatureCompatibility Chests = new FeatureCompatibility("Chest markers");

	internal static readonly FeatureCompatibility Fish = new FeatureCompatibility("Fish markers");

	internal static readonly FeatureCompatibility DistantFish = new FeatureCompatibility("Distant fish discovery");

	internal static readonly FeatureCompatibility Ores = new FeatureCompatibility("Ore markers");

	internal static readonly FeatureCompatibility Mining = new FeatureCompatibility("Mining markers");

	internal static readonly FeatureCompatibility Entrances = new FeatureCompatibility("Region entrances");

	internal static readonly FeatureCompatibility EntranceDestinations = new FeatureCompatibility("Entrance destinations");

	internal static readonly FeatureCompatibility EntranceTooltip = new FeatureCompatibility("Entrance tooltip");

	internal static readonly FeatureCompatibility Escape = new FeatureCompatibility("Escape markers");

	internal static readonly FeatureCompatibility Speed = new FeatureCompatibility("Speed control");

	internal static readonly FeatureCompatibility Purge = new FeatureCompatibility("Entity registry cleanup");
}
