// System
using System.Collections.Generic;

// Unity
using UnityEngine;
using UnityEngine.UI;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector;

namespace GUPS.AntiCheat.Debug
{
    /// <summary>
    /// Screen corner where <see cref="DebugCheatPanel"/> draws the detection log.
    /// </summary>
    public enum EDebugPanelPlace
    {
        /// <summary>
        /// Upper left of the screen.
        /// </summary>
        TopLeft,

        /// <summary>
        /// Upper right of the screen.
        /// </summary>
        TopRight,

        /// <summary>
        /// Lower left of the screen.
        /// </summary>
        BottomLeft,

        /// <summary>
        /// Lower right of the screen.
        /// </summary>
        BottomRight,

        /// <summary>
        /// Middle of the screen.
        /// </summary>
        Center
    }

    /// <summary>
    /// Builds an overlay and lists every detection forwarded by an <see cref="AntiCheatMonitor"/>.
    /// </summary>
    /// <remarks>
    /// Add this component to the AntiCheat Monitor. On <c>Start</c> it builds the overlay and subscribes to
    /// <see cref="AntiCheatMonitor.OnCheatingDetected"/>. Choose <see cref="place"/> to pin the panel to a corner or the center.
    /// </remarks>
    [DisallowMultipleComponent]
    public class DebugCheatPanel : MonoBehaviour
    {
        // Constants
        #region Constants

        /// <summary>
        /// Panel width in reference pixels.
        /// </summary>
        private const float PanelWidth = 680f;

        /// <summary>
        /// Panel height in reference pixels.
        /// </summary>
        private const float PanelHeight = 360f;

        /// <summary>
        /// Gap between the panel and the screen edge.
        /// </summary>
        private const float Margin = 16f;

        /// <summary>
        /// Oldest lines dropped once the log reaches this count.
        /// </summary>
        private const int MaxLines = 40;

        /// <summary>
        /// Overlay sort order, high enough to sit over the game.
        /// </summary>
        private const int SortOrder = 10000;

        #endregion

        // Place
        #region Place

        /// <summary>
        /// Where the panel sits on the screen.
        /// </summary>
        [SerializeField]
        [Tooltip("Where the detection log sits on the screen.")]
        private EDebugPanelPlace place = EDebugPanelPlace.TopLeft;

        /// <summary>
        /// Root rectangle of the dark panel.
        /// </summary>
        private RectTransform panelRect;

        /// <summary>
        /// Moves the panel when <see cref="place"/> changes during play.
        /// </summary>
        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            this.ApplyPlace();
        }

        /// <summary>
        /// Anchors the panel to <see cref="place"/>.
        /// </summary>
        private void ApplyPlace()
        {
            if (this.panelRect == null)
            {
                return;
            }

            Vector2 var_Anchor;
            Vector2 var_Pivot;
            Vector2 var_Position;

            switch (this.place)
            {
                case EDebugPanelPlace.TopRight:
                    var_Anchor = new Vector2(1f, 1f);
                    var_Pivot = new Vector2(1f, 1f);
                    var_Position = new Vector2(-Margin, -Margin);
                    break;

                case EDebugPanelPlace.BottomLeft:
                    var_Anchor = new Vector2(0f, 0f);
                    var_Pivot = new Vector2(0f, 0f);
                    var_Position = new Vector2(Margin, Margin);
                    break;

                case EDebugPanelPlace.BottomRight:
                    var_Anchor = new Vector2(1f, 0f);
                    var_Pivot = new Vector2(1f, 0f);
                    var_Position = new Vector2(-Margin, Margin);
                    break;

                case EDebugPanelPlace.Center:
                    var_Anchor = new Vector2(0.5f, 0.5f);
                    var_Pivot = new Vector2(0.5f, 0.5f);
                    var_Position = Vector2.zero;
                    break;

                default:
                    var_Anchor = new Vector2(0f, 1f);
                    var_Pivot = new Vector2(0f, 1f);
                    var_Position = new Vector2(Margin, -Margin);
                    break;
            }

            this.panelRect.anchorMin = var_Anchor;
            this.panelRect.anchorMax = var_Anchor;
            this.panelRect.pivot = var_Pivot;
            this.panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            this.panelRect.anchoredPosition = var_Position;
        }

        #endregion

        // Overlay
        #region Overlay

        /// <summary>
        /// Scroll view that holds the log.
        /// </summary>
        private ScrollRect scroll;

        /// <summary>
        /// Viewport used to measure the log width.
        /// </summary>
        private RectTransform viewportRect;

        /// <summary>
        /// Content rectangle whose height follows the log text.
        /// </summary>
        private RectTransform contentRect;

        /// <summary>
        /// Text that shows the kept detection lines.
        /// </summary>
        private Text logText;

        /// <summary>
        /// Detection lines currently shown, oldest first.
        /// </summary>
        private readonly List<string> lines = new List<string>();

        /// <summary>
        /// Builds the overlay, then subscribes to the monitor.
        /// </summary>
        private void Start()
        {
            this.BuildOverlay();
            this.Subscribe();
        }

        /// <summary>
        /// Creates the canvas, panel, title, and scrolling log.
        /// </summary>
        private void BuildOverlay()
        {
            Font var_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (var_Font == null)
            {
                UnityEngine.Debug.LogWarning("[AntiCheat] Debug Cheat Panel could not load LegacyRuntime.ttf.");
            }

            GameObject var_CanvasObject = new GameObject("Debug Cheat Panel", typeof(RectTransform));
            var_CanvasObject.transform.SetParent(this.transform, false);

            Canvas var_Canvas = var_CanvasObject.AddComponent<Canvas>();
            var_Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var_Canvas.sortingOrder = SortOrder;

            CanvasScaler var_Scaler = var_CanvasObject.AddComponent<CanvasScaler>();
            var_Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            var_Scaler.referenceResolution = new Vector2(1920f, 1080f);
            var_Scaler.matchWidthOrHeight = 0.5f;

            var_CanvasObject.AddComponent<GraphicRaycaster>();

            GameObject var_PanelObject = new GameObject("Panel", typeof(RectTransform));
            var_PanelObject.transform.SetParent(var_CanvasObject.transform, false);
            this.panelRect = var_PanelObject.GetComponent<RectTransform>();

            Image var_PanelImage = var_PanelObject.AddComponent<Image>();
            var_PanelImage.color = new Color(0f, 0f, 0f, 0.78f);

            this.ApplyPlace();
            this.BuildTitle(var_PanelObject.transform, var_Font);
            this.BuildLog(var_PanelObject.transform, var_Font);
        }

        /// <summary>
        /// Adds the "AntiCheat" title along the top of the panel.
        /// </summary>
        /// <param name="_Parent">Panel transform.</param>
        /// <param name="_Font">Built-in font. May be null.</param>
        private void BuildTitle(Transform _Parent, Font _Font)
        {
            GameObject var_TitleObject = new GameObject("Title", typeof(RectTransform));
            var_TitleObject.transform.SetParent(_Parent, false);

            RectTransform var_TitleRect = var_TitleObject.GetComponent<RectTransform>();
            var_TitleRect.anchorMin = new Vector2(0f, 1f);
            var_TitleRect.anchorMax = new Vector2(1f, 1f);
            var_TitleRect.pivot = new Vector2(0.5f, 1f);
            var_TitleRect.sizeDelta = new Vector2(-16f, 32f);
            var_TitleRect.anchoredPosition = new Vector2(0f, -8f);

            Text var_Title = var_TitleObject.AddComponent<Text>();
            var_Title.font = _Font;
            var_Title.fontSize = 18;
            var_Title.fontStyle = FontStyle.Bold;
            var_Title.color = Color.white;
            var_Title.alignment = TextAnchor.MiddleLeft;
            var_Title.raycastTarget = false;
            var_Title.text = "AntiCheat";
        }

        /// <summary>
        /// Adds the scroll view that lists detection lines.
        /// </summary>
        /// <param name="_Parent">Panel transform.</param>
        /// <param name="_Font">Built-in font. May be null.</param>
        private void BuildLog(Transform _Parent, Font _Font)
        {
            GameObject var_ScrollObject = new GameObject("Log", typeof(RectTransform));
            var_ScrollObject.transform.SetParent(_Parent, false);

            RectTransform var_ScrollRect = var_ScrollObject.GetComponent<RectTransform>();
            var_ScrollRect.anchorMin = Vector2.zero;
            var_ScrollRect.anchorMax = Vector2.one;
            var_ScrollRect.offsetMin = new Vector2(8f, 8f);
            var_ScrollRect.offsetMax = new Vector2(-8f, -44f);

            this.scroll = var_ScrollObject.AddComponent<ScrollRect>();
            this.scroll.horizontal = false;
            this.scroll.vertical = true;
            this.scroll.movementType = ScrollRect.MovementType.Clamped;
            this.scroll.scrollSensitivity = 20f;

            GameObject var_ViewportObject = new GameObject("Viewport", typeof(RectTransform));
            var_ViewportObject.transform.SetParent(var_ScrollObject.transform, false);

            this.viewportRect = var_ViewportObject.GetComponent<RectTransform>();
            this.viewportRect.anchorMin = Vector2.zero;
            this.viewportRect.anchorMax = Vector2.one;
            this.viewportRect.offsetMin = Vector2.zero;
            this.viewportRect.offsetMax = Vector2.zero;

            var_ViewportObject.AddComponent<RectMask2D>();

            Image var_ViewportImage = var_ViewportObject.AddComponent<Image>();
            var_ViewportImage.color = new Color(1f, 1f, 1f, 0.01f);

            GameObject var_ContentObject = new GameObject("Content", typeof(RectTransform));
            var_ContentObject.transform.SetParent(var_ViewportObject.transform, false);

            this.contentRect = var_ContentObject.GetComponent<RectTransform>();
            this.contentRect.anchorMin = new Vector2(0f, 1f);
            this.contentRect.anchorMax = new Vector2(1f, 1f);
            this.contentRect.pivot = new Vector2(0.5f, 1f);
            this.contentRect.offsetMin = Vector2.zero;
            this.contentRect.offsetMax = Vector2.zero;

            this.logText = var_ContentObject.AddComponent<Text>();
            this.logText.font = _Font;
            this.logText.fontSize = 16;
            this.logText.color = Color.white;
            this.logText.alignment = TextAnchor.UpperLeft;
            this.logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            this.logText.verticalOverflow = VerticalWrapMode.Overflow;
            this.logText.supportRichText = false;
            this.logText.raycastTarget = false;
            this.logText.text = string.Empty;

            this.scroll.viewport = this.viewportRect;
            this.scroll.content = this.contentRect;
        }

        /// <summary>
        /// Appends one line and keeps the newest <see cref="MaxLines"/> entries.
        /// </summary>
        /// <param name="_Line">Line to show.</param>
        private void AppendLine(string _Line)
        {
            this.lines.Add(_Line);

            while (this.lines.Count > MaxLines)
            {
                this.lines.RemoveAt(0);
            }

            this.logText.text = string.Join("\n", this.lines);

            Canvas.ForceUpdateCanvases();

            float var_Width = this.viewportRect.rect.width;

            if (var_Width <= 0f)
            {
                var_Width = PanelWidth - 16f;
            }

            this.contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, var_Width);

            float var_Height = this.logText.preferredHeight;
            this.contentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, var_Height);

            Canvas.ForceUpdateCanvases();
            this.scroll.verticalNormalizedPosition = 0f;
        }

        #endregion

        // Monitor
        #region Monitor

        /// <summary>
        /// Monitor this panel is subscribed to.
        /// </summary>
        private AntiCheatMonitor monitor;

        /// <summary>
        /// Subscribes to the monitor on this object, or to <see cref="AntiCheatMonitor.Instance"/>.
        /// </summary>
        private void Subscribe()
        {
            this.monitor = this.GetComponent<AntiCheatMonitor>();

            if (this.monitor == null)
            {
                this.monitor = AntiCheatMonitor.Instance;
            }

            if (this.monitor == null)
            {
                UnityEngine.Debug.LogWarning("[AntiCheat] Debug Cheat Panel found no AntiCheatMonitor.");
                return;
            }

            this.monitor.OnCheatingDetected.AddListener(this.ShowDetection);
        }

        /// <summary>
        /// Drops the subscription so the persistent monitor does not keep this callback.
        /// </summary>
        private void OnDestroy()
        {
            if (this.monitor != null)
            {
                this.monitor.OnCheatingDetected.RemoveListener(this.ShowDetection);
            }
        }

        /// <summary>
        /// Adds one formatted detection line to the overlay.
        /// </summary>
        /// <param name="_Status">Detection forwarded by the monitor.</param>
        private void ShowDetection(ICheatingDetectionStatus _Status)
        {
            if (_Status == null || this.logText == null)
            {
                return;
            }

            this.AppendLine(DebugCheatLog.Format(this.monitor, _Status));
        }

        #endregion
    }
}
