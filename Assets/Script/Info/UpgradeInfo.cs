using UnityEngine;

[DefaultExecutionOrder(-100)]
public class UpgradeInfo : MonoBehaviour
{
    public int id;
    public Activation Values { get; private set; }

    public readonly struct Activation
    {
        public readonly float Damage, DotDamage, Slow, Lifetime, OrbitTime;
        public readonly int DotCount;
        public readonly bool HasDamage;

        public Activation(UpgradeData data)
        {
            int level = data.UpgradeLevel;
            HasDamage = data.damage != null && data.damage.Length > 0;
            Damage = AtLevel(data.damage, level);
            DotDamage = AtLevel(data.dotDamage, level);
            DotCount = AtLevel(data.dotCount, level);
            Slow = AtLevel(data.slow, level, 1f);
            Lifetime = data.lifetime;
            OrbitTime = AtLevel(data.orbitTime, level);
        }
    }

    private void OnEnable() => RefreshActivation();

    public void RefreshActivation() => Values = Capture(id);
    public void SetActivation(Activation values) => Values = values;

    public static Activation Capture(int id)
    {
        return DataManager.Instance != null &&
            DataManager.Instance.upgradeDatasDic.TryGetValue(id, out var data)
            ? new Activation(data)
            : default;
    }

    public static T AtLevel<T>(T[] values, int level, T fallback = default)
    {
        return values != null && values.Length > 0
            ? values[Mathf.Clamp(level, 0, values.Length - 1)]
            : fallback;
    }
}
