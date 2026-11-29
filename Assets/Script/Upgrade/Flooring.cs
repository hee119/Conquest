using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>바닥 장판의 지속 시간과 적 감속 효과를 관리한다.</summary>
public abstract class Flooring : MonoBehaviour
{
    
    protected UpgradeInfo upgradeInfo;
    private readonly HashSet<EnemyMove> enemies = new();
    protected SpriteRenderer spriteRenderer;
    protected PooledObject pooledObject;
    private Color initialColor;

    /// <summary>필요한 컴포넌트와 초기 상태를 준비한다.</summary>
    public void Awake()
    {
        upgradeInfo = GetComponent<UpgradeInfo>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        pooledObject = GetComponent<PooledObject>();
        initialColor = spriteRenderer.color;
    }

    /// <summary>활성화될 때 필요한 이벤트와 동작을 시작한다.</summary>
    protected void OnEnable()
    {
        spriteRenderer.color = initialColor;
        StartCoroutine(DestoryFlooring());
    }

    /// <summary>비활성화될 때 이벤트와 진행 중인 동작을 정리한다.</summary>
    protected virtual void OnDisable()
    {
        StopAllCoroutines();
        foreach (var enemy in enemies)
            if (enemy != null)
                enemy.RemoveSlow(this);
        enemies.Clear();
    }

    protected void SlowDown(GameObject target)
    {
        if (target.TryGetComponent<EnemyMove>(out var enemy))
        {
            enemies.Add(enemy);
            enemy.ApplySlow(this, upgradeInfo.Values.Slow);
        }
    }

    protected void SlowDownClear(EnemyMove enemy)
    {
        if (enemy != null && enemies.Remove(enemy))
            enemy.RemoveSlow(this);
    }

    /// <summary>다른 콜라이더가 진입했을 때 적중 효과를 처리한다.</summary>
    public virtual void HandleEnemyContact(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            SlowDown(other.gameObject);
        }
    }

    /// <summary>다른 콜라이더가 벗어났을 때 적용된 효과를 정리한다.</summary>
    public virtual void HandleEnemyExit(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            SlowDownClear(other.gameObject.GetComponent<EnemyMove>());
        }
    }

    /// <summary>장판을 시간에 따라 축소하고 수명이 끝나면 풀에 반환한다.</summary>
    protected virtual IEnumerator DestoryFlooring()
    {
        Vector3 startScale = transform.localScale;
        Vector3 endScale = new Vector3(0,0,0);
        float timer = 0;
        float duration = upgradeInfo.Values.Lifetime;
        float alpha = initialColor.a;
        Color color = spriteRenderer.color;
        
        while (timer < duration)
        {
            float t = timer / duration;
            timer += Time.deltaTime;
            
            transform.localScale = Vector3.Lerp(startScale,endScale , t);
            spriteRenderer.color = new Color(color.r ,color.g,color.b, Mathf.Lerp(alpha, 0, t));
            yield return null;
        }
        // Transparent renderers and their triggers must not accumulate forever.
        pooledObject.DestroyObj();
    }
}
