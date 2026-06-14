using UnityEngine;
using UnityEditor;

public class CheckStatsLabel
{
    [MenuItem("Coplay/Check Stats Label")]
    public static void Execute()
    {
        var scoreUI = Object.FindObjectOfType<ScoreUI>();
        if (scoreUI == null) { Debug.Log("ScoreUI not found"); return; }

        var so = new SerializedObject(scoreUI);
        var statsField    = so.FindProperty("statsLabelText");
        var scoreField    = so.FindProperty("scoreLabelText");
        var savesField    = so.FindProperty("saves");

        Debug.Log($"[StatsLabel] statsLabelText = '{(statsField != null ? statsField.stringValue : "FIELD NOT FOUND")}'");
        Debug.Log($"[StatsLabel] scoreLabelText = '{(scoreField != null ? scoreField.stringValue : "FIELD NOT FOUND")}'");

        // Also check GameManager values
        var gm = Object.FindObjectOfType<GameManager>();
        if (gm != null)
            Debug.Log($"[GameManager] score={gm.score} saves={gm.saves} misses={gm.misses} maxCombo={gm.maxCombo}");
    }
}
