using UnityEngine;

/// <summary>
/// One asset that lists every level prefab in play order.
/// Create it with: Assets -> Create -> Cipher Stone -> Level Database.
///
/// Levels use ONE global index (0..49). With 10 levels per zone:
///   zone         = index / 10      (0-based)
///   level in zone = index % 10      (0-based)
/// </summary>
[CreateAssetMenu(fileName = "LevelDatabase", menuName = "Cipher Stone/Level Database")]
public class Level_Database : ScriptableObject
{
    [SerializeField, Min(1)] private int levelsPerZone = 10;

    [Tooltip("Optional display names, one per zone.")]
    [SerializeField] private string[] zoneNames;

    [Tooltip("ALL level prefabs in play order: Zone 1 levels 1-10 first, then Zone 2, and so on.")]
    [SerializeField] private Level[] levels;

    public int LevelsPerZone => levelsPerZone;
    public int LevelCount => levels != null ? levels.Length : 0;
    public int ZoneCount => Mathf.CeilToInt(LevelCount / (float)levelsPerZone);

    public Level GetLevel(int index) => index >= 0 && index < LevelCount ? levels[index] : null;

    public int GetZone(int index) => index / levelsPerZone;
    public int GetLevelInZone(int index) => index % levelsPerZone;
    public int GetGlobalIndex(int zone, int levelInZone) => zone * levelsPerZone + levelInZone;

    /// <summary>Label like "2-5" (zone 2, level 5) for buttons and the HUD.</summary>
    public string GetLevelLabel(int index) => $"{GetZone(index) + 1}-{GetLevelInZone(index) + 1}";

    public string GetZoneName(int zone)
    {
        if (zoneNames != null && zone >= 0 && zone < zoneNames.Length && !string.IsNullOrEmpty(zoneNames[zone]))
            return zoneNames[zone];
        return $"Zone {zone + 1}";
    }
}