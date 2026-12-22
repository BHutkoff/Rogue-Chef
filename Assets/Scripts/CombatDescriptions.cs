using System.Collections.Generic;
using System.Text;

public static class CombatDescriptions
{
    static string Title(string name) => $"<b><size=14><color=#FFCD72>{name}</color></size></b>";

    static string Effect(CookingKeyword keyword, int n, bool player)
    {
        switch (keyword)
        {
            case CookingKeyword.HEAL: return $"Restore up to {n} HP.";
            case CookingKeyword.SATIATION: return $"Immediately add {n} satiation to the enemy.";
            case CookingKeyword.CALCIUM: return $"Block up to {n} attack damage. Unused armor expires after the enemy turn.";
            case CookingKeyword.HEARTY: return $"Stacks carry over between turns. Your next successful recipe adds {n} satiation and uses all stacks.";
            case CookingKeyword.WILT: return $"Each hit deals {n} less damage this turn, down to zero. All WILT expires when the enemy turn ends.";
            case CookingKeyword.SPICY: return player
                ? $"Turn start\n-{n} HP\n-1 stack"
                : $"Enemy turn start\n+{n} satiation, then -1 stack.";
            default: return "";
        }
    }

    public static string Stack(CookingKeyword keyword, int count, bool player) =>
        $"<b><size=14>{keyword.Colored($"  ×{count}")}</size></b>\n" + Effect(keyword, count, player);

    public static string Describe(CookingKeyword keyword, int n)
    {
        string summary = keyword switch
        {
            CookingKeyword.HEAL => $"Restore up to {n} HP now.",
            CookingKeyword.SATIATION => $"Add {n} satiation now.",
            CookingKeyword.CALCIUM => $"Block up to {n} damage this turn.",
            CookingKeyword.HEARTY => $"Keep until your next successful recipe, then add {n} satiation.",
            CookingKeyword.WILT => $"Reduce each hit by {n} damage this turn.",
            CookingKeyword.SPICY => "Add 1 satiation per stack each enemy turn, then remove 1 stack.",
            _ => ""
        };
        return $"<b>{keyword.Colored($" +{n}")}</b>  {summary}";
    }

    public static string TimedSatiation(int n, float turns) =>
        $"<b>{CookingKeyword.SATIATION.Colored($" +{n}")}</b>  Add {n} satiation each turn for {turns} turns.";

    public static string Reduction(CookingKeyword keyword, int amount) =>
        $"<b>{keyword.Colored($" -{amount}")}</b>  " + (keyword == CookingKeyword.SPICY
            ? $"Remove up to {amount} stacks from yourself."
            : $"Remove up to {amount} armor from each enemy.");

    public static string IngredientInfo(Ingredient item, int multiplier = 1)
    {
        var lines = new List<string> {
            $"<b><size=12><color=#FFCD72>{item.ingredientName}</color></size></b>  " +
            $"<color=#E4BC9B>{item.category} • {item.type}</color>"
        };
        if (item.Reduces) lines.Add(Reduction(item.Keyword, item.keywordAmount));
        else if (item.keywordAmount > 0 && item.Keyword != CookingKeyword.None && item.Keyword != CookingKeyword.SPICY)
            lines.Add(Describe(item.Keyword, item.DisplayAmount(multiplier)));
        if (item.Spicy > 0) lines.Add(Describe(CookingKeyword.SPICY, item.Spicy));
        if (item.satiationPerTurn > 0 && item.duration > 0)
            lines.Add(TimedSatiation(item.satiationPerTurn, item.duration));
        if (lines.Count == 1) lines.Add("Recipe ingredient only.");
        return string.Join("\n", lines);
    }

    public static string NextAction(Enemy enemy, Player player, int armor)
    {
        var attack = enemy.NextAction;
        string name = enemy.enemyData.enemyName;
        if (!enemy.WillAct) return Title("Full after digestion") + $"\n{name} will fall asleep before acting.";
        if (attack == null) return Title("Rest") + $"\n{name} has no available attacks and will skip its turn.";
        var message = new StringBuilder(Title(attack.attackName));
        message.Append($"\n\u2022 {name} will use {attack.attackName}.");
        int total = enemy.TotalAttackDamage(attack);
        int blocked = System.Math.Min(total, armor);
        if (attack.damage > 0)
        {
            message.Append($"\n\u2022 Base damage {attack.damage}");
            if (attack.HitCount > 1) message.Append($" x {attack.HitCount}");
            if (enemy.DamageBonus > 0) message.Append($"  (+{enemy.DamageBonus} per hit)");
            int loaded = enemy.IngredientBonus(attack);
            if (attack.damagePerIngredient > 0) message.Append($"  (Loaded Pot +{loaded})");
            int reduction = attack.damage + loaded + enemy.DamageBonus - enemy.PerHit(attack);
            if (reduction > 0) message.Append($"  {CookingKeyword.WILT.Colored()} -{reduction} per hit");
            if (blocked > 0) message.Append($"  {CookingKeyword.CALCIUM.Colored()} -{blocked}");
        }
        else if (attack.nextHitBonus > 0)
            message.Append($"\n\u2022 Next attack gains +{attack.nextHitBonus} per hit.");
        else if (attack.attackName == "Reloading") message.Append("\n\u2022 Loads the next Bulb Blast.");
        else if (attack.spicy == 0) message.Append("\n\u2022 No direct damage.");
        if (attack.spicy > 0)
            message.Append($"\n\u2022 {CookingKeyword.SPICY.Colored($" +{attack.spicy}")} on you. Next turn: {player.Spicy + attack.spicy} damage.");
        message.Append($"\n\u2022 <b>Expected damage taken = {total - blocked}</b>");
        return message.ToString();
    }
}
