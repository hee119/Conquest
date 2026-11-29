using UnityEngine;

/// <summary>부패 포자에 적중한 적에게 독을 붙인다.</summary>
public class RottingSpore : MonoBehaviour
{
    public Collider2D col;
    public int poisonId;
    public Sprite poisonSprite;

    public void ApplyPoison(EnemyCombat enemy, UpgradeInfo.Activation values)
    {
        if (enemy == null || !enemy.isActiveAndEnabled || enemy.isDead || enemy.IsDying ||
            enemy.hp <= 0f || PoolManager.Instance == null)
            return;

        var effect = PoolManager.Instance.Spawn(poisonId, enemy.transform.position);
        if (effect == null) return;
        if (!effect.TryGetComponent<Poison>(out var poison) ||
            !effect.TryGetComponent<DotDamage>(out var dot) ||
            !effect.TryGetComponent<UpgradeInfo>(out var upgrade))
        {
            effect.GetComponent<PooledObject>()?.DestroyObj();
            return;
        }

        upgrade.SetActivation(values);
        if (poisonSprite != null && effect.TryGetComponent<SpriteRenderer>(out var renderer))
            renderer.sprite = poisonSprite;
        poison.isDamage = false;
        dot.SetTarget(enemy.gameObject);
    }
}
