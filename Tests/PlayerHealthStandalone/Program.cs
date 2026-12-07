using System;
using System.Reflection;
using WeaponLab;
using UnityEngine;

internal static class Program
{
    private static int checks;
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception("FAIL " + description);
        checks++;
        Console.WriteLine("PASS " + description);
    }

    private static void Main()
    {
        var health = new PlayerHealth();
        int deaths = 0;
        int changes = 0;
        health.Died += () => deaths++;
        health.Changed += () => changes++;
        health.ResetForNewRun();
        Check(health.CurrentHealth == 10 && health.MaxHealth == 10, "initial 10/10");
        health.TakeDamage(1);
        Check(health.CurrentHealth == 9, "damage subtracts one");
        health.TakeDamage(1);
        Check(health.CurrentHealth == 9, "invulnerability blocks repeated damage");
        Time.time = 0.75f;
        health.TakeDamage(1);
        Check(health.CurrentHealth == 8, "damage allowed at invulnerability expiry");
        health.Heal(1);
        Check(health.CurrentHealth == 9, "healing restores current HP");
        health.Heal(int.MaxValue);
        Check(health.CurrentHealth == 10, "large healing clamps without overflow");
        health.ResetForNewRun();
        Check(health.TrySpendCurrentHealth(9) && health.CurrentHealth == 1, "current HP payment preserves one");
        int before = changes;
        Check(!health.TrySpendCurrentHealth(1) && changes == before, "insufficient payment rejected without notification");
        health.TakeDamage(1);
        health.TakeDamage(100);
        health.Heal(100);
        Check(health.IsDead && health.CurrentHealth == 0 && deaths == 1, "payment grants no immunity; death once; healing cannot revive");
        Check(!health.TrySpendCurrentHealth(1) && !health.TryReduceMaxHealth(1), "dead player cannot pay");
        health.ResetForNewRun();
        Check(!health.IsDead && health.CurrentHealth == 10 && health.MaxHealth == 10, "reset restores alive 10/10");
        Check(health.TryReduceMaxHealth(7) && health.MaxHealth == 3 && health.CurrentHealth == 3, "max HP payment floor and current clamp");
        Check(health.SacrificedMaxHealth == 7 && !health.TryReduceMaxHealth(1), "sacrifice recorded and below-floor request rejected");
        health.Heal(100);
        Check(health.CurrentHealth == 3 && health.MaxHealth == 3, "healing respects sacrificed maximum");
        health.TakeDamage(1);
        Check(health.CurrentHealth == 2, "max HP payment does not grant immunity");
        health.ResetForNewRun();
        Check(health.SacrificedMaxHealth == 0, "reset clears sacrifice");
        health.TakeDamage(int.MaxValue);
        Check(health.CurrentHealth == 0 && health.IsDead && deaths == 2, "reset clears invulnerability and allows next death event");
        health.ResetForNewRun();
        before = changes;
        health.TakeDamage(0); health.TakeDamage(-1); health.Heal(0); health.Heal(-1);
        Check(!health.TrySpendCurrentHealth(0) && !health.TrySpendCurrentHealth(-1) &&
            !health.TryReduceMaxHealth(0) && !health.TryReduceMaxHealth(-1) && changes == before, "nonpositive requests rejected");
        Check(!health.TrySpendCurrentHealth(int.MaxValue) && !health.TryReduceMaxHealth(int.MaxValue), "oversized payments rejected");
        typeof(PlayerHealth).GetField("initialMaxHealth", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(health, 1);
        health.ResetForNewRun();
        Check(health.CurrentHealth == 3 && health.MaxHealth == 3, "invalid initial maximum clamped to three");
        Console.WriteLine("Completed " + checks + " standalone checks. Unity lifecycle, HUD and scene migration not exercised.");
    }
}
