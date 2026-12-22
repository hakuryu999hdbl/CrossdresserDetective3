using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GameManager)), CanEditMultipleObjects]
public class GameManagerEditor : Editor
{
    private static readonly GUIContent BalanceLabel = new GUIContent(
        "暗杀补星净值", "每炸死一名敌人 +2，其他暗杀 +1，普通击杀 -1。净值大于 0 补一星，最多三星。");

    public override void OnInspectorGUI()
    {
        if (targets.Length == 1)
        {
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.IntField(BalanceLabel, ((GameManager)target).AssassinationBalance);
        }

        DrawDefaultInspector();
    }

    public override bool RequiresConstantRepaint() => EditorApplication.isPlaying;
}
