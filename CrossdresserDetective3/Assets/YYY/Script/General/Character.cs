using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Character : MonoBehaviour, IDamageable
{
    [Header("数值")]
    public float maxHealth;
    public float currentHealth;
    public float maxPower;
    public float currentPower;
    public float powerRecoverSpeed;
    public bool StopPowerRecover=false;//在墙上不能回复体力

    [Header("受伤无敌")]
    public float invulnerableDuration;//无敌时长
    float invulnerableCounter;//计数器
    public bool invulnerable;//是否无敌


    public bool skillInvulnerable; // 技能无敌
    internal bool AssassinationProtected { get; set; }
    public bool IsInvulnerable
    {
        get
        {
            return AssassinationProtected || invulnerable || skillInvulnerable;
        }
    }//只要当中有一个true就能算无敌
    

    [Header("受伤击退死亡")]
    public UnityEvent<Character> OnHealthChange;//只要生命值有一点改变，就把Character广播出去到ScriptObject
    public UnityEvent<Transform> OnTakeDamge;
    public UnityEvent OnDie;
    public bool isDead = false;



    private void Start()
    {
        ApplyDifficulty();
        currentHealth = maxHealth;
        currentPower = maxPower;
        //传输Character过去
        OnHealthChange?.Invoke(this);

    }

    internal void ApplyDifficulty()
    {
        if (GameManager.instance == null) return;

        GameDifficulty difficulty = GameManager.instance.Difficulty;
        if ((difficulty == GameDifficulty.Hard && TryGetComponent<PlayerController>(out _)) ||
            (difficulty == GameDifficulty.Easy && TryGetComponent(out EnemyController enemy) && !enemy.IsNpc))
        {
            // 同时限制回血上限，保留原本的无敌、格挡和死亡处理。
            maxHealth = 1f;
            currentHealth = Mathf.Min(currentHealth, maxHealth);
        }
    }

    private void Update()
    {
        if (invulnerable) 
        {
            invulnerableCounter -= Time.deltaTime;
            if (invulnerableCounter <= 0)
            {
                invulnerable = false;
            }
        }



        if (currentPower < maxPower)
        {
            if (!StopPowerRecover)
            {
                currentPower += powerRecoverSpeed * Time.deltaTime;
                currentPower = Mathf.Clamp(currentPower, 0, maxPower);

                OnHealthChange?.Invoke(this);
            }
        }//恢复体力值
    }


    public void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead || AssassinationProtected || !other.CompareTag("DieZone"))
            return;

        isDead = true;
        currentHealth = 0;
        OnHealthChange?.Invoke(this);
        OnDie?.Invoke();
    }

    public void TakeDamage(Attack attacker)
    {
        if (isDead) { return; }//不能鞭尸
        if (IsInvulnerable){ return; }//处于无敌

        //已经成功抓住玩家后，直到投出前暂时无敌
        EnemyController enemy = GetComponent<EnemyController>();

        //if (enemy != null && enemy.isCatching)
        //{
        //    return;
        //}

        // 摩托哥防御反击
        if (enemy != null && !enemy.IsNpc && enemy.TryHandleIncomingAttack(attacker))
        {
            Debug.Log("攻击已被特殊状态处理");
            return;
        }

        // Enemy_5 悬空期间无敌
        if (enemy != null && !enemy.IsNpc && enemy.IgnoreIncomingDamage())
            return;

        // 抓住玩家的敌人无敌
        if (enemy != null && enemy.isCatching)
            return;
        //被抓的玩家也无敌
        PlayerController player = GetComponent<PlayerController>();
        if (player != null && player.isCaptured)
            return;

        bool stealthHit = enemy != null && enemy.IsStealthHit(attacker);
        int damage = attacker.Damage;
        if (!stealthHit && currentHealth > damage)
        {
            currentHealth -= damage;
            TriggerInvulnerable();//打开无敌时间

            //受伤执行击退事件
            OnTakeDamge?.Invoke(attacker.transform);
            GetComponent<PlayerController>()?.OnTakeDamage(attacker); // 玩家直接击退
            GetComponent<EnemyController>()?.OnTakeDamage(attacker); // 敌人直接击退


        }
        else
        {
            currentHealth = 0;

            if (enemy != null)
            {
                var type = attacker.IsExplosion
                    ? EnemyController.KillType.ExplosionAssassination
                    : EnemyController.KillType.HealthDepleted;
                if (stealthHit)
                {
                    type = EnemyController.KillType.Assassination;
                    enemy.frameEvent_Audio?._Attack_largeSword();
                }
                enemy.SetKillingBlow(attacker, type);
            }

            //触发死亡
            OnDie?.Invoke();

            isDead = true;
        }



        //传输Character过去
        OnHealthChange?.Invoke(this);

    }



    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        //传输Character过去
        OnHealthChange?.Invoke(this);

        UIManager.instance.GreenScreen.SetActive(true); // 玩家回血绿屏幕


    }//非Attack系的直接回血端口


    void TriggerInvulnerable() 
    {
        if (!invulnerable)
        {
            invulnerable = true;
            invulnerableCounter = invulnerableDuration;
        }
    }//触发无敌


    public void OnSlide(int cost) 
    {
        currentPower -= cost;
        currentPower = Mathf.Clamp(currentPower, 0, maxPower);

        //传输Character过去
        OnHealthChange?.Invoke(this);

    }//体力消耗传输




}
