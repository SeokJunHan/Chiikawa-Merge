using UnityEditor;
using UnityEngine;

namespace UsagiGame.Editor
{
    [CustomEditor(typeof(DropItemActor))]
    public sealed class DropItemActorEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            using var editing = new EditorGUI.DisabledScope(Application.isPlaying);
            serializedObject.Update();
            SerializedProperty shape = serializedObject.FindProperty("colliderShape");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(shape);
            bool changed = EditorGUI.EndChangeCheck();
            DrawPropertiesExcluding(serializedObject, "m_Script", "colliderShape");
            serializedObject.ApplyModifiedProperties();

            if (EditorUtility.IsPersistent(target))
            {
                EditorGUILayout.HelpBox("충돌체를 추가하거나 원을 다시 맞추려면 프리팹을 열어 주세요.", MessageType.Info);
                return;
            }

            bool fit = GUILayout.Button("Polygon 기준으로 Circle 추가 / 다시 맞추기");
            if (!fit && !changed) return;

            var actor = (DropItemActor)target;
            var polygonRef = serializedObject.FindProperty("spriteCollider");
            var polygon = polygonRef.objectReferenceValue as PolygonCollider2D;
            if (polygon == null && !actor.TryGetComponent(out polygon))
                polygon = Undo.AddComponent<PolygonCollider2D>(actor.gameObject);
            if (!polygon.TryGetComponent(out CircleCollider2D circle))
            {
                circle = Undo.AddComponent<CircleCollider2D>(polygon.gameObject);
                circle.sharedMaterial = polygon.sharedMaterial;
            }

            Undo.RecordObjects(new Object[] { polygon, circle }, "Fit Drop Item Collider");
            actor.FitCircle(polygon, circle);
            polygon.enabled = shape.enumValueIndex == 0;
            circle.enabled = !polygon.enabled;
            PrefabUtility.RecordPrefabInstancePropertyModifications(polygon);
            PrefabUtility.RecordPrefabInstancePropertyModifications(circle);
            polygonRef.objectReferenceValue = polygon;
            serializedObject.FindProperty("circleCollider").objectReferenceValue = circle;
            serializedObject.ApplyModifiedProperties();
        }
    }
}
