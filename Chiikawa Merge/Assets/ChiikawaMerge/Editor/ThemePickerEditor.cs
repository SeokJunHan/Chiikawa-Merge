using UnityEditor;
using UnityEngine;

namespace UsagiGame.Editor
{
    [CustomEditor(typeof(ThemePicker))]
    public sealed class ThemePickerEditor : UnityEditor.Editor
    {
        private PreviewRenderUtility preview;
        private RenderTexture image;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var picker = (ThemePicker)target;
            if (GUILayout.Button("배율 적용 · 미리보기"))
            {
                if (Application.IsPlaying(picker))
                    picker.Open();
                else
                    RenderPopup(picker);
            }

            if (image)
            {
                var rect = GUILayoutUtility.GetAspectRect((float)image.width / image.height);
                GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
            }
        }

        private void RenderPopup(ThemePicker source)
        {
            ReleasePreview();
            preview = new PreviewRenderUtility();
            var canvasObject = new GameObject("Theme Preview", typeof(RectTransform), typeof(Canvas));
            preview.AddSingleGO(canvasObject);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            Vector2 size = new Vector2(1080, 1920);
            var sourceCanvas = source.GetComponentInParent<Canvas>(true);
            if (sourceCanvas)
            {
                var actual = ((RectTransform)sourceCanvas.rootCanvas.transform).rect.size;
                if (actual.x > 0 && actual.y > 0) size = actual;
            }
            ((RectTransform)canvas.transform).sizeDelta = size;
            var copy = Instantiate(source, canvas.transform, false);
            copy.Open();
            Canvas.ForceUpdateCanvases();

            var camera = preview.camera;
            camera.transform.SetPositionAndRotation(new Vector3(0, 0, -10), Quaternion.identity);
            camera.orthographic = true;
            camera.orthographicSize = size.y * .5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.white;
            float scale = Mathf.Min(1f, 1024f / Mathf.Max(size.x, size.y));
            image = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(size.x * scale)),
                Mathf.Max(1, Mathf.RoundToInt(size.y * scale)), 24);
            camera.targetTexture = image;
            camera.aspect = size.x / size.y;
            camera.Render();
            camera.targetTexture = null;
            preview.Cleanup();
            preview = null;
        }

        private void OnDisable() => ReleasePreview();

        private void ReleasePreview()
        {
            preview?.Cleanup();
            preview = null;
            if (image) DestroyImmediate(image);
        }
    }
}
