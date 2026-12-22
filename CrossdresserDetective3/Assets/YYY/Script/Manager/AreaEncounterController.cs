using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaEncounterController : MonoBehaviour
{
    [Header("敌人生成")]
    public GameObject[] enemyPrefabs; // 敌人预制体数组
    public Transform[] spawnPoints;   // 生成点数组
    [Tooltip("实际生成指定的敌人预制体时触发关卡教学提示，留空则不触发。")]
    [SerializeField] private GameObject tutorialEnemyPrefab;
    [Tooltip("生成 NPC 并关闭视野。增援使用 Enemy Prefabs 和 Spawn Points 各自的第一项。")]
    public bool spawnAsNpc;
    [SerializeField] private float spawnHeightAdjustment;
    [SerializeField, Range(0f, 1f)] private float spawnSpread = 1f;

    [Tooltip("在生成角色的 FOVHolder 位置附加监视器，暴露前作为监视者巡逻。")]
    public bool attachMonitor;
    [SerializeField, HideInInspector] private GameObject monitorPrefab;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (monitorPrefab == null)
            monitorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/YYY/Prefab/Enemy/Monitor.prefab");
    }
#endif

    [Tooltip("NPC 生成器产出的角色死亡时，使用此增援皮肤。Default 使用原有皮肤设置。")]
    public EnemySkin reinforcementSkin;

    internal static Vector3 GetSpawnPosition(Transform spawnPoint, float offsetX)
    {
        // 出生点是门框，敌人出生在门框下方的地面高度。
        return spawnPoint.position + new Vector3(offsetX, -1.5f, -1f);
    }

    internal static void OpenSpawnDoor(Transform spawnPoint)
    {
        if (spawnPoint.TryGetComponent<Animator>(out var animator))
            animator.SetTrigger("Open");
    }

    private List<GameObject> aliveEnemies = new List<GameObject>();
    private bool areaActivated = false;//是否被触发一遍

    [Header("面包车模式：延迟1秒生成敌人")]
    public bool isVan = false;

    private void Start()
    {
        GameManager.instance.IsEnemyCreator(this);
    }


    private void OnTriggerEnter2D(Collider2D collision)
    {

        if (areaActivated)
            return;

        PlayerController player =
            collision.GetComponentInParent<PlayerController>();

        if (player == null)
            return;
        ActivateArea();
        //Invoke(nameof(ActivateArea), 0.5f);//有些场景直接出来会碰到来不及触发

    }

    void ActivateArea()
    {

        areaActivated = true;

        if (isVan)
        {
            StartCoroutine(VanSpawnDelay());
        }
        else
        {
            SpawnEnemies();
        }


    }
    IEnumerator VanSpawnDelay()
    {
        // 先触发面包车动画
        foreach (Transform spawnPoint in spawnPoints)
        {
            Animator animator = spawnPoint.GetComponent<Animator>();

            if (animator != null)
                animator.SetTrigger("Open");
        }

        yield return new WaitForSeconds(1f);

        SpawnEnemies();
    }


    public void SpawnEnemies() 
    {
        var player = GameManager.instance != null ? GameManager.instance.player : null;
        var suspicion = player != null ? player.GetComponent<PlayerSuspicion>() : null;
        bool exposed = suspicion != null && suspicion.IsExposed;
        bool eliminate = GameManager.IsEliminateStage;
        bool useNpcSettings = spawnAsNpc && !eliminate;
        bool spawnNpc = useNpcSettings && !exposed;
        EnemyController npcReinforcement = null;
        if (useNpcSettings && enemyPrefabs.Length > 0 && enemyPrefabs[0] != null)
            npcReinforcement = enemyPrefabs[0].GetComponent<EnemyController>();

        //areaActivated = true;

        // 生成敌人
        foreach (GameObject enemyPrefab in enemyPrefabs)
        {
            if (enemyPrefab == null)
                continue;

            int randomIndex = Random.Range(0, spawnPoints.Length);
            Transform spawnPoint = spawnPoints[randomIndex];

            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(0.5f, 1.5f);
            Vector3 spawnPosition = GetSpawnPosition(spawnPoint, offset.x * spawnSpread);
            spawnPosition.y += spawnHeightAdjustment;

            GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            aliveEnemies.Add(enemy);


            //记录为非场景单个敌人，区域生成敌人
            EnemyController enemyController = enemy.GetComponent<EnemyController>();
            if (enemyController != null)
            {
                enemyController.isAreaSpawnedEnemy = true;

                // 门出生巡逻，面包车出生直接追击
                enemyController.chasePlayerOnSpawn = isVan;

                // 面包车生成的敌人使用小偷皮肤，由 StageSkin 统一应用。
                if (isVan)
                    enemyController.isThief = true;

                if (useNpcSettings)
                    enemyController.ConfigureNpcSpawn(npcReinforcement, spawnPoints[0], reinforcementSkin, spawnNpc);

                if (eliminate || exposed)
                    enemyController.RevealAsHostile();

                // After exposure, future spawns remain ordinary hostile enemies.
                if (attachMonitor && !eliminate && !exposed)
                    AttachMonitor(enemyController);

                if (enemyPrefab == tutorialEnemyPrefab && UIManager.instance != null)
                    UIManager.instance.ShowEncounterTutorial();
            }



            OpenSpawnDoor(spawnPoint);

        }

        // 4. 监听敌人是否全部死亡
        StartCoroutine(CheckEnemiesDead());
    }



    private void AttachMonitor(EnemyController enemy)
    {
        // A monitor must be a sibling of FOVHolder: the original FOV is disabled
        // while undercover, so parenting inside it would also disable the monitor.
        if (enemy.GetComponentInChildren<SurveillanceMonitor>(true) != null)
            return;
        if (monitorPrefab == null)
        {
            Debug.LogError("生成器缺少 Monitor 预设体引用，请在编辑器重新勾选 Attach Monitor。", this);
            return;
        }
        Transform fov = enemy.CheckArea != null ? enemy.CheckArea.transform : null;
        Transform parent = fov != null && fov.parent != null ? fov.parent : enemy.transform;
        GameObject monitor = Instantiate(monitorPrefab, parent, false);
        if (fov != null)
        {
            monitor.transform.localPosition = fov.localPosition;
            monitor.transform.localRotation = fov.localRotation;
            monitor.transform.localScale = fov.localScale;
        }
    }

    System.Collections.IEnumerator CheckEnemiesDead()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);

            aliveEnemies.RemoveAll(e =>
            {
                if (e == null) return true;

                EnemyController enemy = e.GetComponent<EnemyController>();
                if (enemy != null && enemy.isDead) return true;

                return false;
            });

            if (aliveEnemies.Count == 0)
            {
                GameManager.instance.EnemyCleanOver(this);

                //Destroy(gameObject);
                yield break;
            }
        }
    }
}
