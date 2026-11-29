using System;
using UnityEngine;

public class BulletMove : MonoBehaviour
{
    protected BulletInfo bulletInfo;
    protected PooledObject pooledObject;
    public GameObject target;
    protected Rigidbody2D rb;
    private bool impactConsumed;

    protected virtual void OnEnable()
    {
        impactConsumed = false;
    }

   
    public void Awake()
    {
        bulletInfo = GetComponent<BulletInfo>();
        pooledObject = GetComponent<PooledObject>();
        rb = GetComponent<Rigidbody2D>();
    }

   

    public virtual void Move()
    {
        Vector2 direction = target.transform.position - transform.position;
        rb.linearVelocity = direction.normalized * bulletInfo.speed;
    }

    public void MoveInDirection(Vector2 direction)
    {
        if (rb == null || bulletInfo == null) return;
        rb.linearVelocity = direction.normalized * bulletInfo.speed;
    }

    public virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (impactConsumed || !isActiveAndEnabled || target == null ||
            other.CompareTag("Enemy"))
            return;

        PlayerCombat player = null;
        if (target.CompareTag("Player"))
        {
            player = other.GetComponentInParent<PlayerCombat>();
            if (player == null)
                return;
        }
        else if (!other.CompareTag(target.tag))
        {
            return;
        }

        // Reserve the impact before damage or effect callbacks can run.
        impactConsumed = true;
        OnImpact();
        if (player != null && bulletInfo != null)
            player.TakeDamage(bulletInfo.damage);
        pooledObject?.DestroyObj();
    }

    protected virtual void OnImpact() { }
}
