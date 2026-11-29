using System.Collections;
using UnityEngine;

/// <summary>화상 상태와 지속 피해를 관리한다.</summary>
public class Burn : DotDamage
{
    public void TargetBurn(GameObject target)
    {
        if (target == null || target.layer != LayerMask.NameToLayer("Enemy") ||
            !target.TryGetComponent<EnemyCombat>(out var enemy) || enemy.isBurn ||
            enemy.isDead || enemy.IsDying || !enemy.isActiveAndEnabled)
        {
            pooledObject?.DestroyObj();
            return;
        }

        BindTarget(enemy);
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        if (col != null)
            col.enabled = false;

        transform.SetParent(target.transform);
        transform.localPosition = Vector3.zero;
        enemy.isBurn = true;
        SoundManager.Instance?.Play(SoundIds.EnemyBurn, enemy: enemy);
        dotDamage = StartCoroutine(BurnCoroutine());
    }

    private IEnumerator BurnCoroutine()
    {
        var values = upgradeInfo.Values;
        DealDamage(values.DotDamage);
        if (IsSameTarget && (enemyCombat.isDead || enemyCombat.IsDying))
            yield return PlayDotAnimation();

        for (int tick = 0; tick < values.DotCount && CanDamageTarget; tick++)
        {
            yield return PlayDotAnimation();
            if (!CanDamageTarget)
                break;
            DealDamage(values.DotDamage);
        }

        pooledObject.DestroyObj();
    }

    protected override void OnDisable()
    {
        if (IsSameTarget)
            enemyCombat.isBurn = false;
        base.OnDisable();
    }
}
