using UnityEngine;

/// <summary>A pooled pixel bolt that hits the first enemy along its travel path.</summary>
public sealed class MageProjectile : MonoBehaviour
{
    [SerializeField] private int projectileDataId = 201;

    private Vector2 direction;
    private float speed;
    private float launchRange;
    private float remainingRange;
    private float damage;
    private int remainingPierces;
    private int chainCount;
    private float chainRange;
    private bool chainTriggered;
    private bool isFlying;
    private readonly BasicAttackHitHistory localHits = new BasicAttackHitHistory();
    private BasicAttackHitHistory hitHistory;
    private EnemyCombat homingTarget;
    private (int Id, uint Version) homingIdentity;

    private TrailRenderer trail;
    private SkillInfo skillInfo;
    private PooledObject pooledObject;

    private void Awake()
    {
        trail = GetComponent<TrailRenderer>();
        skillInfo = GetComponent<SkillInfo>();
        pooledObject = GetComponent<PooledObject>();
    }

    public void Launch(Vector2 position, Vector2 travelDirection,
        float travelSpeed, float range, float hitDamage,
        int pierceCount = 0, int chainedTargets = 0, float chainedRange = 0f,
        EnemyCombat target = null, BasicAttackHitHistory sharedHits = null)
    {
        transform.position = position;
        direction = travelDirection.sqrMagnitude > 0.0001f
            ? travelDirection.normalized
            : Vector2.right;
        transform.rotation = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        speed = travelSpeed;
        launchRange = range;
        remainingRange = range;
        damage = hitDamage;
        remainingPierces = Mathf.Max(0, pierceCount);
        chainCount = Mathf.Max(0, chainedTargets);
        chainRange = Mathf.Max(0f, chainedRange);
        chainTriggered = false;
        homingTarget = target;
        homingIdentity = target != null ? BasicAttackHitHistory.GetIdentity(target) : default;
        if (sharedHits != null)
        {
            hitHistory = sharedHits;
        }
        else if (chainCount > 0 && chainRange > 0f)
        {
            // Chain projectiles can outlive this pooled instance.
            hitHistory = new BasicAttackHitHistory();
        }
        else
        {
            localHits.Clear();
            hitHistory = localHits;
        }
        if (skillInfo != null)
        {
            skillInfo.skillDamage = damage;
        }
        if (trail != null)
        {
            trail.emitting = false;
            trail.Clear();
            trail.emitting = true;
        }
        isFlying = true;
    }

    private void OnDisable()
    {
        isFlying = false;
        hitHistory = null;
    }

    public void ClearTrail()
    {
        if (trail == null)
            trail = GetComponent<TrailRenderer>();
        if (trail == null)
            return;

        trail.emitting = false;
        trail.Clear();
    }

    private void FixedUpdate()
    {
        if (!isFlying)
            return;

        if (homingTarget != null && homingTarget.gameObject.activeInHierarchy &&
            !homingTarget.isDead && BasicAttackHitHistory.GetIdentity(homingTarget) == homingIdentity &&
            !hitHistory.Contains(homingTarget))
        {
            Vector2 targetDirection =
                (Vector2)homingTarget.transform.position - (Vector2)transform.position;
            if (targetDirection.sqrMagnitude > 0.0001f)
            {
                direction = targetDirection.normalized;
                transform.rotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            }
        }
        else
        {
            homingTarget = null;
        }

        float distance = speed * Time.fixedDeltaTime;
        transform.position += (Vector3)(direction * distance);
        remainingRange -= distance;
        if (remainingRange <= 0f)
            ReturnToPool();
    }

    /// <summary>몬스터의 적중 판정에서 이미 맞힌 대상인지 확인한다.</summary>
    public bool TryRegisterEnemyHit(EnemyCombat enemy)
    {
        return isFlying && enemy != null && hitHistory.TryRegister(enemy);
    }

    /// <summary>피해 판정 후 연쇄를 생성하고 관통 횟수를 소비한다.</summary>
    public void HandleEnemyContact(EnemyCombat enemy)
    {
        if (!chainTriggered && chainCount > 0 && chainRange > 0f)
        {
            chainTriggered = true;
            SpawnNextChainProjectile(enemy);
        }

        if (remainingPierces <= 0)
        {
            ReturnToPool();
            return;
        }

        remainingPierces--;
    }

    private void SpawnNextChainProjectile(EnemyCombat currentTarget)
    {
        if (PoolManager.Instance == null)
            return;

        Vector2 origin = currentTarget.transform.position;
        EnemyCombat nextTarget = FindNearestChainTarget(origin);
        if (nextTarget == null)
            return;

        Vector2 nextDirection =
            (Vector2)nextTarget.transform.position - origin;
        if (nextDirection.sqrMagnitude <= 0.0001f)
            return;

        nextDirection.Normalize();
        origin += nextDirection * 0.1f;
        GameObject projectileObject = PoolManager.Instance.Spawn(projectileDataId, origin);
        if (projectileObject == null)
            return;

        MageProjectile projectile = projectileObject.GetComponent<MageProjectile>();
        if (projectile == null)
        {
            projectileObject.GetComponent<PooledObject>()?.DestroyObj();
            return;
        }

        CopySortingTo(projectileObject);
        projectile.Launch(
            origin,
            nextDirection,
            speed,
            launchRange,
            damage,
            0,
            chainCount - 1,
            chainRange,
            nextTarget,
            hitHistory);
    }

    private EnemyCombat FindNearestChainTarget(Vector2 origin)
    {
        int enemyLayer = LayerMask.GetMask("Enemy");
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, chainRange, enemyLayer);
        EnemyCombat nearest = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (Collider2D hit in hits)
        {
            EnemyCombat candidate = hit != null
                ? hit.GetComponentInParent<EnemyCombat>()
                : null;
            if (candidate == null || candidate.isDead ||
                !candidate.gameObject.activeInHierarchy ||
                hitHistory.Contains(candidate))
            {
                continue;
            }

            float distance = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
            if (distance >= nearestDistance)
                continue;

            nearest = candidate;
            nearestDistance = distance;
        }

        return nearest;
    }

    private void CopySortingTo(GameObject projectileObject)
    {
        SpriteRenderer sourceRenderer = GetComponent<SpriteRenderer>();
        SpriteRenderer targetRenderer = projectileObject.GetComponent<SpriteRenderer>();
        if (sourceRenderer != null && targetRenderer != null)
        {
            targetRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
            targetRenderer.sortingOrder = sourceRenderer.sortingOrder;
        }

        TrailRenderer targetTrail = projectileObject.GetComponent<TrailRenderer>();
        if (trail != null && targetTrail != null)
        {
            targetTrail.sortingLayerID = trail.sortingLayerID;
            targetTrail.sortingOrder = trail.sortingOrder;
        }
    }

    private void ReturnToPool()
    {
        if (!isFlying)
            return;

        // A physics step can queue several contacts before the bolt is disabled.
        // End this flight before releasing it so those callbacks cannot release it twice.
        isFlying = false;
        hitHistory = null;
        homingTarget = null;
        ClearTrail();
        if (pooledObject != null)
            pooledObject.DestroyObj();
        else
            gameObject.SetActive(false);
    }
}
