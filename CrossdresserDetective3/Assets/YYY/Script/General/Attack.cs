using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Attack : MonoBehaviour
{
    public Character owner;
    internal bool IsPlayerKatanaStrike { get; private set; }
    [SerializeField] private bool isExplosion;
    internal bool IsExplosion => isExplosion;
    internal IDamageable ExclusiveTarget { get; set; }
    internal int Damage => IsPlayerKatanaStrike ? KatanaDamage : damage;
    internal int HitEffectType => hitEffectOverride ?? hitEffectType;

    private const int KatanaDamage = 15;
    private int? hitEffectOverride;

    [Header("伤害数值")]
    public int damage = 10;
    public int hitEffectType;//0打击 1斩击
    public bool TurnOnBomb = false;//子弹点燃炸药

    [Header("击飞参数")]
    public float knockbackX = 5f;
    public float knockbackY = 0f;
    public float hurtTime = 0.2f;
    public bool clearVelocity = true;



    private HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();




    private void OnEnable()
    {
        hitTargets.Clear();
    }

    internal void SetPlayerHit(int effectType, bool isKatanaStrike)
    {
        hitEffectOverride = effectType;
        IsPlayerKatanaStrike = isKatanaStrike;
    }

    private void OnDisable()
    {
        hitEffectOverride = null;
        IsPlayerKatanaStrike = false;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        Hit(other.GetComponentInParent<IDamageable>());
    }

    // 弹体已经穿过闪避中的角色，后续 Stay 回调不再对该角色结算。下次启用时一并清空。
    internal void IgnoreTarget(IDamageable target) => hitTargets.Add(target);

    internal void Hit(IDamageable target)
    {
        if (target != null && (ExclusiveTarget == null || target == ExclusiveTarget) && hitTargets.Add(target))
            target.TakeDamage(this);
    }


}

