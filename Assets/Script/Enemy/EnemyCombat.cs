using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemyCombat : MonoBehaviour, ICombat
{
    private static readonly HashSet<EnemyCombat> activeEnemies = new HashSet<EnemyCombat>();

    public static bool HasLivingEnemies
    {
        get
        {
            foreach (EnemyCombat enemy in activeEnemies)
                if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.isDead)
                    return true;
            return false;
        }
    }

    public static int LivingEnemyCount
    {
        get
        {
            int count = 0;
            foreach (EnemyCombat enemy in activeEnemies)
                if (enemy != null && enemy.gameObject.activeInHierarchy && !enemy.isDead)
                    count++;
            return count;
        }
    }

    public static int CountLivingEnemiesById(Dictionary<int, int> counts)
    {
        counts.Clear();
        int total = 0;
        foreach (EnemyCombat enemy in activeEnemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.isDead) continue;
            if (BossHealthSource.IsRegisteredBoss(enemy)) continue;
            if (!enemy.IsWaveAutoSpawned) continue;
            total++;
            if (enemy.enemyInfo == null) continue;
            int id = enemy.enemyInfo.id;
            counts.TryGetValue(id, out int count);
            counts[id] = count + 1;
        }
        return total;
    }

    protected EnemySpriteAnimation anim;
    protected Animator bossAnimator;

    public float maxHp { get; set; }
    public float hp {get; set;}

    public bool isDead = false;
    public bool IsWaveAutoSpawned { get; set; }
    public bool isBurn = false;

    protected bool isInvincible = false;
    protected bool isDying = false;
    public bool IsDying => isDying;

    [SerializeField]
    protected ParticleSystem hitParticle;

    [Header("Hit 후 사망")]
    public string hitStateName = "Hit";
    public float hitMaxWait = 1f;

    protected PooledObject pooledObject;
    protected SpriteRenderer[] spriteRenderers;
    private Collider2D bodyCollider;

    public EnemyInfo enemyInfo;
    public EnemyMove enemyMove;

    public event Action hpUpdate;

    protected virtual bool PlayHitOnNonLethalDamage => true;

    protected virtual void PrepareDeathAnimation() { }

    public void Awake()
    {
        anim = GetComponent<EnemySpriteAnimation>();
        bossAnimator = GetComponent<Animator>();
        pooledObject = GetComponent<PooledObject>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();

        enemyInfo = GetComponent<EnemyInfo>();
        enemyMove = GetComponent<EnemyMove>();
        bodyCollider = GetComponent<Collider2D>();
    }

    public static int CurrentCharacterId => CharacterManager.Instance != null
        ? CharacterManager.Instance.currentCharacterId
        : GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerInfo>()?.id ?? 1;

    public static float CalculateDamage(float baseDamage, PlayerData stats, out bool critical,
        float? attackPowerOverride = null)
    {
        float damage = Mathf.Max(0f, baseDamage) + Mathf.Max(0f, attackPowerOverride ?? stats.damage);
        critical = Random.Range(0, 100) < stats.criticalChance;
        return critical ? damage * stats.criticalDamage : damage;
    }

    public int LastDamageSourceId { get; private set; }

    public void TakeDamage(int upgradeId, float damage, Vector2 hitPoint)
    {
        if (isDead || isDying || !gameObject.activeInHierarchy) return;
        int characterId = CurrentCharacterId;
        if (DataManager.Instance == null ||
            !DataManager.Instance.playerDatasDic.TryGetValue(characterId, out var stats)) return;
        LastDamageSourceId = upgradeId;
        bool isUpgrade = DataManager.Instance.upgradeDatasDic.ContainsKey(upgradeId);
        float? attackPowerOverride = isUpgrade
            ? UpgradeManager.Instance != null ? UpgradeManager.Instance.UpgradeAttackPowerBonus : 0f
            : (float?)null;
        float finalDamage = CalculateDamage(damage, stats, out bool critical, attackPowerOverride);
        ApplyDamage(finalDamage, hitPoint, critical);
    }

    // Enemy explosions do not use the player's attack or critical stats.
    public void TakeRawDamage(float damage, Vector2 hitPoint) => ApplyDamage(damage, hitPoint, false);

    private void ApplyDamage(float damage, Vector2 hitPoint, bool critical)
    {
        if (!isDead && !isDying && !isInvincible && gameObject.activeInHierarchy)
        {
            damage *= 1f - Mathf.Clamp(enemyInfo != null ? enemyInfo.defense : 0f, 0f, 100f) / 100f;
            if (damage <= 0f) return;
            StartCoroutine(InvincibleCor());

            hp -= damage;
            DamageNumberDisplay.Show(hitPoint, damage, critical);
            hpUpdate?.Invoke();

            if (SoundManager.Instance != null)
                SoundManager.Instance.Play(SoundIds.EnemyHit, enemy: this);

            if (hitParticle != null)
                hitParticle.Play();

            if (hp <= 0)
                PrepareDeathAnimation();

            bool hasHit = false;
            if (hp <= 0 || PlayHitOnNonLethalDamage)
            {
                if (anim != null)
                    hasHit = (hp > 0 && anim.IsPlaying("Hit")) || anim.Hit();
                else if (HasAnimatorParameter("Hit"))
                {
                    bossAnimator.SetTrigger("Hit");
                    hasHit = true;
                }
            }

            HitFlash();

            var game = GameManager.Instance;
            var pool = PoolManager.Instance;
            if (game != null && pool != null)
            {
                if (game.burnChance > 0 && !isBurn && Random.Range(0, 100) < game.burnChance)
                {
                    var effect = pool.Spawn(game.burnPrefabId, transform.position);
                    if (effect != null && effect.TryGetComponent<Burn>(out var burn))
                        burn.TargetBurn(gameObject);
                    else if (effect != null)
                        effect.GetComponent<PooledObject>()?.DestroyObj();
                }

                if (game.moldChance > 0 && Random.Range(0, 100) < game.moldChance)
                {
                    var effect = pool.Spawn(game.moldPrefabId, hitPoint);
                    if (effect != null && effect.TryGetComponent<Mold>(out var mold))
                    {
                        effect.transform.SetParent(transform);
                        mold.TargetMushroom(gameObject);
                    }
                    else if (effect != null)
                        effect.GetComponent<PooledObject>()?.DestroyObj();
                }
            }

            if (hp <= 0)
            {
                if (hasHit)
                {
                    StartCoroutine(DieAfterHitCor());
                }
                else if (hitParticle != null)
                {
                    // Keep the pooled enemy alive briefly so a lethal hit's
                    // particle can render before the whole object is disabled.
                    StartCoroutine(DieAfterParticleCor());
                }
                else
                {
                    Die();
                }
            }
        }
    }

    protected virtual void OnEnable()
    {
        activeEnemies.Add(this);
        IsWaveAutoSpawned = false;
        if (hitParticle != null)
            hitParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        isDead = false;
        isDying = false;
        isInvincible = false;
        isBurn = false;

        ResetHealth(enemyInfo != null ? enemyInfo.hp : maxHp);
        if (bodyCollider != null)
            bodyCollider.enabled = true;

        if (spriteRenderers != null)
        {
            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = Color.white;
            }
        }
    }

    protected virtual void OnDisable()
    {
        activeEnemies.Remove(this);
    }

    public void ResetHealth(float maximum)
    {
        maxHp = Mathf.Max(0f, maximum);
        hp = maxHp;
        hpUpdate?.Invoke();
    }

    private IEnumerator DieAfterHitCor()
    {
        isDying = true;

        float t = 0f;
        if (anim != null)
        {
            while (anim.IsPlaying("Hit") && t < hitMaxWait)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
        else if (bossAnimator != null)
        {
            while (t < 0.3f && !bossAnimator.GetCurrentAnimatorStateInfo(0).IsName(hitStateName))
            {
                t += Time.deltaTime;
                yield return null;
            }
            t = 0f;
            while (t < hitMaxWait)
            {
                var info = bossAnimator.GetCurrentAnimatorStateInfo(0);
                if (!info.IsName(hitStateName) || info.normalizedTime >= 1f) break;
                t += Time.deltaTime;
                yield return null;
            }
        }

        Die();
    }

    private IEnumerator DieAfterParticleCor()
    {
        isDying = true;
        if (bodyCollider != null)
            bodyCollider.enabled = false;

        yield return new WaitForSeconds(0.25f);
        Die();
    }

    public virtual void Die()
    {
        if (isDead)
            return;

        bool isStageBoss = BossHealthSource.IsRegisteredBoss(this);
        isDead = true;
        isDying = false;

        // Only the registered stage boss grants the level reward; its normal
        // split enemies retain their existing experience drops.
        if (!isStageBoss)
            PoolManager.Instance.Spawn(enemyInfo.dropExpOrbId, transform.position);

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (child.TryGetComponent<DotDamage>(out var dot))
            {
                child.SetParent(null, true);
            }

            if (child.TryGetComponent<Mold>(out var mus))
            {
                child.SetParent(null, true);

                mus.BeginExplosion();
            }
        }

        pooledObject.DestroyObj();
    }

    public void HitFlash()
    {
        if (!isDead && gameObject.activeInHierarchy)
        {
            StartCoroutine(HitFlashCor());
        }
    }

    public IEnumerator HitFlashCor()
    {
        if (!isDead && gameObject.activeInHierarchy)
        {
            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                spriteRenderer.color = Color.red;
            }

            yield return new WaitForSeconds(0.1f);

            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = Color.white;
            }
        }
    }

    private IEnumerator InvincibleCor()
    {
        isInvincible = true;

        yield return new WaitForSeconds(0.1f);

        isInvincible = false;
    }

    /// <summary>공격 정보를 읽어 몬스터 쪽에서 피해·치명타·관통 소모를 처리한다.</summary>
    public void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !gameObject.activeInHierarchy) return;
        var bullet = other.GetComponentInParent<BulletMove>();
        if (bullet != null && bullet.target != null && bullet.target.CompareTag("Enemy"))
        {
            var info = bullet.GetComponent<BulletInfo>();
            if (info != null) TakeDamage(info.id, info.damage, bodyCollider != null ? bodyCollider.ClosestPoint(other.transform.position) : transform.position);
            bullet.GetComponent<PooledObject>()?.DestroyObj();
            return;
        }
        Vector2 point = bodyCollider != null ? bodyCollider.ClosestPoint(other.transform.position) : transform.position;
        if (other.CompareTag("Skill"))
        {
            var skill = other.GetComponentInParent<SkillInfo>();
            if (skill == null) return;
            var projectile = skill.GetComponent<MageProjectile>();
            if (projectile != null)
            {
                if (!projectile.TryRegisterEnemyHit(this)) return;
            }
            else if (skill.TryGetComponent<BasicAttackInstanceState>(out var basicAttack) &&
                     !basicAttack.TryRegisterEnemyHit(this))
            {
                return;
            }
            if (!isInvincible && !isDead && !isDying)
                TakeDamage(skill.skillId, skill.skillDamage, point);
            if (projectile != null) projectile.HandleEnemyContact(this);
            else skill.GetComponent<BasicAttackChainRelay>()?.HandleEnemyContact(this);
            return;
        }
        var poison = other.GetComponentInParent<Poison>();
        if (poison != null) { if (!isDead && !isDying) poison.HandleEnemyContact(bodyCollider); return; }
        if (!other.CompareTag("Upgrade")) return;
        var source = other.GetComponentInParent<UpgradeInfo>();
        if (source == null) return;
        var floor = source.GetComponent<Flooring>();
        if (floor != null) { if (!isDead && !isDying) floor.HandleEnemyContact(bodyCollider); return; }
        var lava = source.GetComponent<LavaField>();
        if (lava != null) { if (!isDead && !isDying) lava.HandleEnemyContact(bodyCollider); return; }
        // DOT, mushrooms and targeted lightning apply damage on their own timed ticks.
        if (source.GetComponent<DotDamage>() != null || source.GetComponent<Mold>() != null ||
            source.GetComponent<Lightning>() != null) return;
        var fireStorm = source.GetComponent<FireStorm>();
        if (fireStorm != null && fireStorm.removeFromTarget == gameObject) return;
        if (!isInvincible && !isDead && !isDying && source.Values.HasDamage)
            TakeDamage(source.id, source.Values.Damage, point);
        source.GetComponent<Chain>()?.HandleEnemyContact(bodyCollider);
        // Consumption still occurs on invincible enemies; persistent orbiting effects remain.
        source.GetComponent<HomingProjectile>()?.HandleEnemyContact(bodyCollider);
    }

    /// <summary>장판을 벗어나면 해당 장판의 감속 중첩을 해제한다.</summary>
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Upgrade")) return;
        other.GetComponentInParent<Flooring>()?.HandleEnemyExit(bodyCollider);
    }

    protected bool HasAnimatorParameter(string paramName)
    {
        if (bossAnimator == null) return false;
        foreach (var parameter in bossAnimator.parameters)
            if (parameter.name == paramName) return true;
        return false;
    }
}
