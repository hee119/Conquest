using UnityEngine;

[RequireComponent(typeof(PooledObject), typeof(Collider2D))]
public sealed class HealthPickup : MonoBehaviour
{
    public const int PoolId = 7000;
    public int id = PoolId;

    private int healPercent;
    private PooledObject pooledObject;

    private void Awake()
    {
        pooledObject = GetComponent<PooledObject>();
    }

    public void Configure(int percent)
    {
        healPercent = Mathf.Clamp(percent, 0, 100);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        PlayerCombat combat = other.GetComponent<PlayerCombat>();
        if (combat == null || combat.isDead || combat.hp >= combat.maxHp)
            return;

        combat.Heal(combat.maxHp * (healPercent / 100f));
        pooledObject.DestroyObj();
    }
}
