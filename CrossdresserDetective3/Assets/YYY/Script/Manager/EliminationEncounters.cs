using UnityEngine;

// 复用地图时，只在歼灭关卡启用这组敌人和生成器，避免其他任务登记它们。
public sealed class EliminationEncounters : MonoBehaviour
{
    [SerializeField] private GameObject encounters = null;

    private void Awake()
    {
        encounters.SetActive(GameManager.IsEliminateStage);
    }
}
