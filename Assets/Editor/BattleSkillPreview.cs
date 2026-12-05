using System.Linq;
using DefenceGame.Bootstrap;
using DefenceGame.Core;
using UnityEditor;
using UnityEngine;

internal static class BattleSkillPreview
{
    private const string MenuPath = "Tools/전투 HUD/스킬 열기 및 마나 충전";

    [MenuItem(MenuPath, true)]
    private static bool CanPreview()
    {
        return EditorApplication.isPlaying && GetBattle() != null;
    }

    [MenuItem(MenuPath)]
    private static void EnableSkills()
    {
        var battle = GetBattle();
        if (!EditorApplication.isPlaying || battle == null) return;

        var abilities = battle.Abilities;
        // Preview values for testing the HUD in Play Mode.
        AddIfMissing(abilities, new AbilitySpec("blast", 35, 4f));
        AddIfMissing(abilities, new AbilitySpec("manifest", 55, 12f));
        abilities.Mana.Add(abilities.Mana.Max);
    }

    private static CompositionRoot GetBattle()
    {
        var root = Object.FindFirstObjectByType<CompositionRoot>();
        return root != null && root.Abilities != null && root.BattleState != null && !root.BattleState.IsFinished
            ? root : null;
    }

    private static void AddIfMissing(AbilitySet abilities, AbilitySpec spec)
    {
        if (!abilities.Abilities.Any(ability => ability.Spec.Id == spec.Id))
            abilities.Add(spec);
    }
}
