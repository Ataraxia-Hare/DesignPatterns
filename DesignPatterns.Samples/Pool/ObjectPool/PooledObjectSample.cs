using DesignPatterns.Pool;

namespace DesignPatterns.Samples.Pool;

/// <summary>Shows how to reuse damage events without passing around a pool.</summary>
internal static class PooledObjectSample
{
    /// <summary>Processes two events using the same type-specific pool.</summary>
    public static void Run()
    {
        ReportDamage(123, 100);
        ReportDamage(456, 25);
    }

    private static void ReportDamage(int targetId, int damage)
    {
        var info = DamageInfo.Rent();
        try
        {
            info.TargetId = targetId;
            info.Damage = damage;
            Console.WriteLine($"Target {info.TargetId} took {info.Damage} damage.");
        }
        finally
        {
            DamageInfo.Return(info);
        }
    }

    private sealed class DamageInfo : PooledObject<DamageInfo>
    {
        public int Damage { get; set; }
        public int TargetId { get; set; }

        public override void Reset()
        {
            Damage = 0;
            TargetId = 0;
        }
    }
}
