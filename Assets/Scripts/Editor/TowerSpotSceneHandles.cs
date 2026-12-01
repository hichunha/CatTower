#if UNITY_EDITOR
using CatDogTD;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TowerSpot))]
public sealed class TowerSpotSceneHandles : Editor
{
    private void OnSceneGUI()
    {
        var spot = (TowerSpot)target;
        Vector3 baseAnchor = spot.TowerVisualBasePosition;
        float handleSize = HandleUtility.GetHandleSize(baseAnchor);

        Handles.color = new Color(0.1f, 0.95f, 1f, 1f);
        Handles.Label(baseAnchor + Vector3.up * handleSize * 0.18f, "Tower base — drag to align");

        EditorGUI.BeginChangeCheck();
        Vector3 movedAnchor = Handles.PositionHandle(baseAnchor, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(spot, "Align Tower Base");
            var serializedSpot = new SerializedObject(spot);
            SerializedProperty offset = serializedSpot.FindProperty("towerVisualOffset");
            Vector3 defaultAnchor = spot.CircleCenter + Vector3.down * (spot.BuildCircleDiameter * 0.5f);
            Vector3 localOffset = spot.transform.InverseTransformVector(movedAnchor - defaultAnchor);
            offset.vector2Value = new Vector2(localOffset.x, localOffset.y);
            serializedSpot.ApplyModifiedProperties();
            EditorUtility.SetDirty(spot);
        }
    }
}
#endif
