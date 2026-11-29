using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Mold 증강 관련 동작과 상태를 관리한다.</summary>
public class Mold : MonoBehaviour
{
    public Animator animator;

    [SerializeField]
    public List<Sprite> sprites = new List<Sprite>();

    public SpriteRenderer spriteRenderer;
    public UpgradeInfo upgradeInfo;

    protected int id;

    Coroutine targetMoldCor;
    private PooledObject pooledObject;
    private bool burstStarted;
    private bool detonated;
    private UpgradeInfo.Activation poisonValues;

    /// <summary>필요한 컴포넌트와 초기 상태를 준비한다.</summary>
    public void Awake()
    {
        spriteRenderer =
            GetComponent<SpriteRenderer>();

        animator =
            GetComponent<Animator>();

        upgradeInfo =
            GetComponent<UpgradeInfo>();

        id = upgradeInfo.id;
        pooledObject = GetComponent<PooledObject>();
    }

    /// <summary>활성화될 때 필요한 이벤트와 동작을 시작한다.</summary>
    private void OnEnable()
    {
        burstStarted = false;
        detonated = false;
        if (TryGetComponent<RottingSpore>(out var spore))
            poisonValues = UpgradeInfo.Capture(spore.poisonId);
        if (animator != null)
        {
            animator.enabled = true;
            animator.ResetTrigger("Boom");
            animator.Play("Empty", 0, 0f);
        }

        if (spriteRenderer != null &&
            sprites.Count > 0)
        {
            spriteRenderer.sprite =
                sprites[0];
        }
    }

    /// <summary>TargetMushroom 동작을 처리한다.</summary>
    public void TargetMushroom(GameObject target)
    {
        targetMoldCor =
            StartCoroutine(
                TargetMoldCor()
            );
    }

    /// <summary>TargetMoldCor 동작을 처리한다.</summary>
    public virtual IEnumerator TargetMoldCor()
    {
        animator.enabled = false;

        int i = 1;

        UnityEngine.Debug.Log(
            "Mushroom 시작 / Sprite 개수 : " +
            sprites.Count
        );

        while (i < sprites.Count)
        {
            /// <summary>WaitForSeconds 동작을 처리한다.</summary>
            yield return new WaitForSeconds(3f);

            UnityEngine.Debug.Log(
                $"변경 전 : {spriteRenderer.sprite?.name} → 변경 : {sprites[i]?.name}"
            );

            spriteRenderer.sprite =
                sprites[i];

            UnityEngine.Debug.Log(
                $"변경 후 : {spriteRenderer.sprite?.name}"
            );

            i++;
        }

        UnityEngine.Debug.Log("Boom!");

        BeginExplosion();
    }

    public void BeginExplosion()
    {
        if (burstStarted || detonated || !isActiveAndEnabled)
            return;
        burstStarted = true;
        if (targetMoldCor != null)
        {
            StopCoroutine(targetMoldCor);
            targetMoldCor = null;
        }
        if (animator == null)
        {
            Boom();
            return;
        }
        animator.enabled = true;
        animator.SetTrigger("Boom");
    }

    /// <summary>Boom 동작을 처리한다.</summary>
    public virtual void Boom()
    {
        if (detonated || !isActiveAndEnabled)
            return;
        detonated = true;
        SoundManager.Instance?.Play(SoundIds.MoldPop);
        if (TryGetComponent<Collider2D>(out var collider))
        {
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(LayerMask.GetMask("Enemy"));
            var hits = new List<Collider2D>();
            var damaged = new HashSet<EnemyCombat>();
            collider.Overlap(filter, hits);

            TryGetComponent<RottingSpore>(out var spore);
            foreach (var hit in hits)
            {
                if (hit == null) continue;
                var enemy = hit.GetComponentInParent<EnemyCombat>();
                if (enemy == null || enemy.isDead || enemy.IsDying || enemy.hp <= 0f || !damaged.Add(enemy))
                    continue;

                var targetPool = enemy.GetComponent<PooledObject>();
                uint version = targetPool != null ? targetPool.SpawnVersion : 0;
                enemy.TakeDamage(id, upgradeInfo.Values.Damage, hit.ClosestPoint(transform.position));
                if (spore != null && (targetPool == null || targetPool.SpawnVersion == version))
                    spore.ApplyPoison(enemy, poisonValues);
            }
        }

        if (pooledObject != null && pooledObject.IsSpawned)
            pooledObject.DestroyObj();
        else
            gameObject.SetActive(false);
    }

    /// <summary>비활성화될 때 이벤트와 진행 중인 동작을 정리한다.</summary>
    private void OnDisable()
    {
        if (targetMoldCor != null)
        {
            StopCoroutine(targetMoldCor);
            targetMoldCor = null;
        }

        if (spriteRenderer != null &&
            sprites.Count > 0)
        {
            spriteRenderer.sprite =
                sprites[0];
        }
    }
}