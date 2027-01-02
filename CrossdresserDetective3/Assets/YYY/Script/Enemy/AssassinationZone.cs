using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

// 挂在敌人根节点下，随根节点翻转。碰撞体只供重叠查询，不参与伤害、抓取或视野接触。
[DisallowMultipleComponent, RequireComponent(typeof(BoxCollider2D))]
public sealed class AssassinationZone : MonoBehaviour
{
    private enum Victim { Girl, Man, FatMan, YYY }
    [SerializeField] private Victim victim;
    private const string AttackerClip = "YYY/YYY_Assassinated_YYY_2";
    private string VictimClip => victim switch
    {
        Victim.Girl => "GIrl/Girl_Assassinated_YYY", // 工程中的目录确实是 GIrl
        Victim.Man when enemy is Enemy_6 => "Man/Man_BlackMan_Assassinated_YYY",
        Victim.Man => "Man/Man_Assassinated_YYY",
        Victim.FatMan => "FatMan/FatMan_Assassinated_YYY",
        _ => "YYY/YYY_Assassinated_YYY_1"
    };

    private static readonly List<Collider2D> overlaps = new List<Collider2D>(8);
    private static readonly RaycastHit2D[] wallHit = new RaycastHit2D[1];
    private static readonly Collider2D[] bodyHit = new Collider2D[1];
    private static ContactFilter2D zones, solids;
    private EnemyController enemy;
    private SkeletonMecanim rig;
    private Spine.Animation clip, attackerClip;
    private PlayerController player;
    private SkeletonRenderer attacker;
    private MeshRenderer playerMesh;
    private Spine.Bone attackerPelvis;
    private Vector3 previousHitOffset;
    private UpdateTiming previousTiming;
    private bool wasHidden, running, hit, ended;
    private float elapsed, pelvisOffset;
    private Spine.ExposedList<Spine.Event> events;

    private void Awake()
    {
        zones.SetLayerMask(LayerMask.GetMask("CheckArea"));
        zones.useTriggers = true;
        // 掩体和烟雾的 Obstacle 触发器仅遮挡视线，实体墙仍应阻止接近和收招。
        solids.SetLayerMask(LayerMask.GetMask("Ground", "Obstacle"));
        solids.useTriggers = false;
        enemy = GetComponentInParent<EnemyController>();
        rig = enemy.frameEvent.GetComponent<SkeletonMecanim>();
    }

    internal static bool BlockedByWall(Vector2 from, Vector2 to)
    {
        return Physics2D.Linecast(from, to, solids, wallHit) != 0;
    }

    internal static bool CanReturnTo(Vector2 start, Vector2 end, Vector2 size)
    {
        Vector2 delta = end - start;
        return Physics2D.OverlapCapsule(end, size, CapsuleDirection2D.Vertical, 0f, solids, bodyHit) == 0 &&
               Physics2D.CapsuleCast(start, size, CapsuleDirection2D.Vertical, 0f, delta.normalized,
                   solids, wallHit, delta.magnitude) == 0;
    }

    internal static AssassinationZone FindNearest(PlayerController player)
    {
        // 玩家下蹲会改变胶囊的尺寸和中心。持续检测实际身体范围，敌人走过玩家时也能触发。
        var body = player.coll;
        if (body == null || !body.enabled) return null;
        Bounds bounds = body.bounds;
        Vector2 position = player.transform.position;
        Physics2D.OverlapCapsule(bounds.center, bounds.size, body.direction, 0f, zones, overlaps);
        AssassinationZone nearest = null;
        float best = float.PositiveInfinity;
        foreach (var collider in overlaps)
        {
            if (!collider.TryGetComponent<AssassinationZone>(out var zone) || !zone.isActiveAndEnabled)
                continue;
            var target = zone.enemy;
            Vector2 delta = position - (Vector2)target.transform.position;
            if (Mathf.Abs(delta.y) > 0.55f || delta.x * target.transform.lossyScale.x >= 0f ||
                !target.CanStartAssassination(player) || !zone.HasClips())
                continue;
            float distance = delta.sqrMagnitude;
            if (nearest != null && (distance > best || (distance == best && nearest.GetInstanceID() < zone.GetInstanceID())))
                continue;
            if (BlockedByWall(position, target.transform.position)) continue;
            best = distance;
            nearest = zone;
        }
        overlaps.Clear();
        return nearest;
    }

    private bool HasClips()
    {
        if (rig == null || !rig.isActiveAndEnabled || !rig.valid) return false;
        if (clip == null) clip = rig.Skeleton.Data.FindAnimation(VictimClip);
        if (victim == Victim.YYY && attackerClip == null)
            attackerClip = rig.Skeleton.Data.FindAnimation(AttackerClip);
        return clip != null && (victim != Victim.YYY || attackerClip != null);
    }

    internal void Begin(PlayerController owner)
    {
        if (running) return;
        var playerRig = owner.frameEvent.GetComponent<SkeletonMecanim>();
        playerMesh = playerRig.GetComponent<MeshRenderer>();
        wasHidden = playerMesh.forceRenderingOff;
        previousTiming = rig.UpdateTiming;
        player = owner;
        running = true;
        hit = ended = false;
        elapsed = 0f;
        try
        {
            player.BeginAssassination(this);
            playerMesh.forceRenderingOff = true;
            enemy.BeginAssassination(this);
            if (enemy.Hit_Effect != null) previousHitOffset = enemy.Hit_Effect.transform.localPosition;
            enemy.anim.enabled = false;
            rig.UpdateTiming = UpdateTiming.ManualUpdate;

            // 使用导入的 Spine 动画时间轴，不需要为每个敌人 Animator 新增状态或过渡。
            if (victim == Victim.YYY)
                CreateAttacker(playerRig);
            else
                enemy.ReadCurrentGame(player);

            rig.Skeleton.SetToSetupPose();
            events ??= new Spine.ExposedList<Spine.Event>();
            Sample(-1f, 0f);
            var skeleton = (attacker != null ? attacker : rig).Skeleton;
            pelvisOffset = skeleton.FindBone("YYY_PELVIS").WorldX - skeleton.FindBone("YYY_All").WorldX;
        }
        catch
        {
            Cancel();
            throw;
        }
    }

    private void CreateAttacker(SkeletonMecanim playerRig)
    {
        // 两份 YYY 共用同一个敌人原点和时钟，保留各自的皮肤。
        attacker = SkeletonRenderer.NewSpineGameObject<SkeletonRenderer>(rig.skeletonDataAsset);
        // Spine 的 Vertex Lit 材质依赖网格法线，运行时新建的渲染器默认不生成法线。
        attacker.addNormals = playerRig.addNormals;
        attacker.calculateTangents = playerRig.calculateTangents;
        attacker.name = "Assassination Attacker";
        attacker.gameObject.layer = rig.gameObject.layer;
        attacker.transform.SetParent(rig.transform, false);
        var source = rig.GetComponent<MeshRenderer>();
        var mesh = attacker.GetComponent<MeshRenderer>();
        mesh.sortingLayerID = source.sortingLayerID;
        mesh.sortingOrder = source.sortingOrder + 1;
        attacker.Skeleton.SetSkin(playerRig.Skeleton.Skin);
        attacker.Skeleton.SetToSetupPose();
        attackerPelvis = attacker.Skeleton.FindBone("YYY_PELVIS");
    }

    private void Update()
    {
        if (!running) return;
        if (player == null || enemy == null || !player.isActiveAndEnabled || !enemy.isActiveAndEnabled ||
            player.isInCutscene || player.isDead || enemy.isDead || GameManager.instance == null ||
            GameManager.instance.gameOver || GameManager.instance.PlayerWin)
        {
            Cancel();
            return;
        }
        if (Time.deltaTime <= 0f) return;

        try
        {
            float previous = elapsed;
            elapsed = Mathf.Min(clip.Duration, elapsed + Time.deltaTime);
            Sample(previous, elapsed);
            // End 提前一帧，补采样最后的落脚姿势。即使以后移除了事件也不会锁死。
            if (!ended && elapsed < clip.Duration) return;
            if (elapsed < clip.Duration) Sample(elapsed, clip.Duration);
            Finish(true);
        }
        catch
        {
            Cancel();
            throw;
        }
    }

    private void Sample(float last, float time)
    {
        Apply(rig.Skeleton, clip, last, time, true);
        if (attacker != null)
            Apply(attacker.Skeleton, attackerClip, last, time, false);
    }

    private void Apply(Spine.Skeleton skeleton, Spine.Animation animation, float last, float time, bool primary)
    {
        events.Clear();
        skeleton.Update(last < 0f ? 0f : time - last);
        animation.Apply(skeleton, last, time, false, events, 1f, Spine.MixBlend.Setup, Spine.MixDirection.In);
        // 扫腿的镜像键只有 +1/-1。两帧间线性插值会在高刷新率下把整个人压到零宽。
        if (!primary) attackerPelvis.ScaleX = Mathf.Sign(attackerPelvis.ScaleX);
        skeleton.UpdateWorldTransform(last < 0f ? Spine.Skeleton.Physics.Reset : Spine.Skeleton.Physics.Update);
        for (int i = 0; i < events.Count; ++i)
        {
            string cue = events.Items[i].Data.Name;
            if (cue == "AssassinationHit")
            {
                if (primary && !hit)
                {
                    hit = true;
                    // 头部骨骼名称的大小写因角色而异，插槽统一使用角色名前缀。
                    var head = skeleton.FindSlot(victim + "_Head")?.Bone;
                    Vector3 point = head == null ? enemy.transform.position :
                        rig.transform.TransformPoint(head.WorldX + head.A * head.Data.Length * 0.5f,
                                                     head.WorldY + head.C * head.Data.Length * 0.5f, 0f);
                    enemy.OnAssassinationHit(player, point);
                }
            }
            else if (cue == "EndAssassination")
            {
                if (primary) ended = true;
            }
            else if (enemy.frameEvent_Audio != null)
                enemy.frameEvent_Audio.PlayAssassinationCue(cue);
        }
    }

    private void OnDisable() => Cancel();
    internal void Cancel() => Finish(false);

    private void Finish(bool completed)
    {
        if (!running) return;
        running = false;
        try
        {
            if (completed)
            {
                var skeleton = (attacker != null ? attacker : rig).Skeleton;
                float x = skeleton.FindBone("YYY_PELVIS").WorldX - pelvisOffset;
                player.ReturnFromAssassination(rig.transform.TransformPoint(x, 0f, 0f).x, enemy.transform.lossyScale.x);
                // 受击者保持最后一帧，不再叠播普通死亡。合体骨架只移除攻击者。
                if (victim != Victim.YYY)
                    foreach (var slot in rig.Skeleton.Slots)
                        if (slot.Data.Name.StartsWith("YYY_", System.StringComparison.Ordinal))
                            slot.Attachment = null;
            }
            else if (enemy != null && rig != null)
            {
                rig.UpdateTiming = previousTiming;
                enemy.anim.enabled = true;
                rig.Skeleton.SetToSetupPose();
            }
        }
        finally
        {
            if (attacker != null)
            {
                attacker.gameObject.SetActive(false);
                Destroy(attacker.gameObject);
                attacker = null;
                attackerPelvis = null;
            }
            if (hit && enemy != null && enemy.Hit_Effect != null)
            {
                enemy.Hit_Effect.SetActive(false);
                enemy.Hit_Effect.transform.localPosition = previousHitOffset;
            }
            if (playerMesh != null) playerMesh.forceRenderingOff = wasHidden;
            if (player != null) player.EndAssassination();
            player = null;
            if (enemy != null) enemy.EndAssassination(completed);
        }
    }
}
