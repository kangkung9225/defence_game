using System;

namespace DefenceGame.Core
{
    public static class SanctumPurchase
    {
        public static bool TryUnlock(ProgressData progress, IProgressStore store, string skillId, int price)
        {
            if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (string.IsNullOrWhiteSpace(skillId)) throw new ArgumentException(nameof(skillId));
            if (store == null || progress == null || progress.SchemaVersion > ProgressData.CurrentSchemaVersion ||
                progress.Points < price || progress.GetUpgradeLevel(skillId) > 0) return false;

            var previous = progress.FindUpgrade(skillId);
            int previousLevel = previous?.Level ?? 0;
            progress.Points -= price;
            progress.SetUpgradeLevel(skillId, 1);
            try
            {
                store.Save(progress);
            }
            catch
            {
                progress.Points += price;
                if (previous == null) progress.Upgrades.Remove(progress.FindUpgrade(skillId));
                else previous.Level = previousLevel;
                throw;
            }
            return true;
        }
    }
}
