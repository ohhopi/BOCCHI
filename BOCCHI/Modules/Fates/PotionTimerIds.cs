namespace BOCCHI.Modules.Fates;

public static class PotionTimerIds
{
    public const uint PersistentPotsFateId = 1976;

    public const uint PleadingPotsFateId = 1977;

    public static readonly uint[] All = [PersistentPotsFateId, PleadingPotsFateId];

    public static bool IsPotionFate(uint fateId)
    {
        return fateId is PersistentPotsFateId or PleadingPotsFateId;
    }

    public static uint GetOtherPotionFateId(uint fateId)
    {
        return fateId == PersistentPotsFateId ? PleadingPotsFateId : PersistentPotsFateId;
    }
}
