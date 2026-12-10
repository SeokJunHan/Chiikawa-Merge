using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class RankingView : MonoBehaviour
    {
        private const int NicknameLimit = 16;
        [SerializeField] private RectTransform board, spinner;
        [SerializeField] private GameObject nameDialog;
        [SerializeField] private TMP_Text mine, message, namePrompt;
        [SerializeField] private Button retry, close, save, cancel;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private TMP_Text[] slots;

        private readonly List<string> records = new();
        private readonly HashSet<long> displayed = new();
        private TMP_Text nicknameLabel;
        private string next;
        private bool loading;
        private int version;
        private int firstVisible = -1;
        private float rowHeight;

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void UsagiNicknameOpen(string value, int limit);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void UsagiNicknameLayout(float x, float y, float width, float height);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern string UsagiNicknameRead();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void UsagiNicknameReadOnly(int locked);
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void UsagiNicknameClose();

        private bool webInputOpen;
        private bool previousCapture;
        private readonly Vector3[] inputCorners = new Vector3[4];

        private void PositionWebInput()
        {
            var canvas = input.textComponent.canvas.rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            ((RectTransform)input.transform).GetWorldCorners(inputCorners);
            var min = RectTransformUtility.WorldToScreenPoint(camera, inputCorners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(camera, inputCorners[2]);
            UsagiNicknameLayout(min.x / Screen.width, 1f - max.y / Screen.height,
                (max.x - min.x) / Screen.width, (max.y - min.y) / Screen.height);
        }
#else
        private void Awake() => input.onValueChanged.AddListener(LimitNickname);

        private void LimitNickname(string text)
        {
            if (text.Length <= NicknameLimit) return;
            string limited = TruncateNickname(text.Normalize());
            if (limited != text) input.SetTextWithoutNotify(limited);
        }
#endif

        // The server counts Unicode code points, so a surrogate pair takes one slot.
        private static string TruncateNickname(string text)
        {
            int end = 0;
            for (int count = 0; count < NicknameLimit && end < text.Length; count++)
                end += char.IsSurrogatePair(text, end) ? 2 : 1;
            return text.Substring(0, end);
        }

        public void InitializeHome(TMP_Text label)
        {
            nicknameLabel = label;
            label.text = RankingClient.Registered ? RankingClient.Nickname : "닉네임";
            if (!RankingClient.Registered) EditName();
            else _ = RankingClient.StartSession();
        }

        public static RankingView AttachResult(RectTransform panel)
        {
            var view = Instantiate(Resources.Load<GameObject>("RankingPanel"), panel, false).GetComponent<RankingView>();
            view.board.anchorMin = new Vector2(.06f, .16f);
            view.board.anchorMax = new Vector2(.94f, .66f);
            view.close.gameObject.SetActive(false);
            return view;
        }

        public void OpenResult()
        {
            OpenBoard();
            if (!RankingClient.Registered) EditName();
        }

        public void EditName()
        {
            nameDialog.SetActive(true);
            namePrompt.text = $"닉네임을 입력해 주세요 (1~{NicknameLimit}자)";
            input.text = RankingClient.Nickname;
            cancel.gameObject.SetActive(RankingClient.Registered);
            cancel.interactable = save.interactable = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!webInputOpen) previousCapture = WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput = false;
            input.enabled = false;
            webInputOpen = true;
            UsagiNicknameOpen(input.text, NicknameLimit);
            Canvas.ForceUpdateCanvases();
            PositionWebInput();
#else
            input.ActivateInputField();
#endif
        }

        public void CloseName()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (webInputOpen)
            {
                webInputOpen = false;
                UsagiNicknameClose();
                WebGLInput.captureAllKeyboardInput = previousCapture;
            }
#endif
            nameDialog.SetActive(false);
        }

        public async void SaveName()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!webInputOpen || !save.interactable) return;
            string committed = UsagiNicknameRead();
            if (committed == null) return;
            input.text = committed;
#endif
            string value = input.text.Trim();
            if (value.Length == 0) { namePrompt.text = "닉네임을 입력해 주세요."; return; }
            if (value.Length > NicknameLimit && TruncateNickname(value) != value)
            {
                namePrompt.text = $"닉네임은 최대 {NicknameLimit}자까지 입력할 수 있어요.";
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            UsagiNicknameReadOnly(1);
#endif
            save.interactable = cancel.interactable = false;
            try
            {
                await RankingClient.SaveName(value);
                if (!this || !nameDialog.activeInHierarchy) return;
                if (nicknameLabel) nicknameLabel.text = RankingClient.Nickname;
                CloseName();
                if (board.gameObject.activeSelf) OpenBoard();
            }
            catch (Exception e)
            {
                if (!this) return;
#if UNITY_WEBGL && !UNITY_EDITOR
                if (webInputOpen) UsagiNicknameReadOnly(0);
#endif
                namePrompt.text = e.Message;
                save.interactable = cancel.interactable = true;
            }
        }

        public void OpenBoard()
        {
            CloseBoard();
            board.gameObject.SetActive(true);
            mine.gameObject.SetActive(false);
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
            RefreshRows();
            if (RankingClient.Registered) Load(true);
        }

        public void Retry() => Load(records.Count == 0);

        private async void Load(bool first)
        {
            if (loading || !board.gameObject.activeInHierarchy) return;
            int active = version;
            loading = true;
            spinner.gameObject.SetActive(true);
            retry.gameObject.SetActive(false);
            message.text = first ? "랭킹을 불러오는 중…" : "다음 기록을 불러오는 중…";
            try
            {
                if (first)
                {
                    await RankingClient.FlushScore();
                    if (!this || version != active) return;
                }
                var page = await RankingClient.Fetch(first ? null : next);
                if (!this || version != active) return;
                bool hasScore = page.mine != null && page.mine.rank > 0;
                mine.gameObject.SetActive(hasScore);
                if (hasScore) mine.text = "내 랭킹   " + FormatRow(page.mine);
                scroll.viewport.anchorMax = new Vector2(scroll.viewport.anchorMax.x, hasScore ? .73f : .85f);
                foreach (var row in page.rows)
                    if (displayed.Add(row.id)) records.Add(FormatRow(row));
                next = page.next;
                firstVisible = -1;
                RefreshRows();
                message.text = records.Count == 0 ? "아직 등록된 기록이 없어요." : "";
            }
            catch (Exception e)
            {
                if (!this || version != active) return;
                message.text = e.Message;
                retry.gameObject.SetActive(true);
            }
            finally
            {
                if (this && version == active)
                {
                    loading = false;
                    spinner.gameObject.SetActive(false);
                }
            }
        }

        private static string FormatRow(RankRow row) => $"{row.rank:N0}위   {row.nickname}   {row.score:N0}점";

        private void RefreshRows()
        {
            // Reuse the authored rows even when the viewport grows or the list has thousands of scores.
            float height = Mathf.Max(66f, scroll.viewport.rect.height / (slots.Length - 1));
            int start = Mathf.Clamp(Mathf.FloorToInt(scroll.content.anchoredPosition.y / height), 0, records.Count);
            if (firstVisible == start && Mathf.Approximately(rowHeight, height)) return;
            firstVisible = start;
            rowHeight = height;
            scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, records.Count * height);
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                int index = start + i;
                bool visible = index < records.Count;
                slot.gameObject.SetActive(visible);
                if (!visible) continue;
                slot.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                slot.rectTransform.anchoredPosition = Vector2.down * (index * height);
                slot.text = records[index];
            }
        }

        private void LateUpdate()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (webInputOpen) PositionWebInput();
#endif
            if (!board.gameObject.activeSelf) return;
            RefreshRows();
            if (spinner.gameObject.activeSelf) spinner.Rotate(0, 0, -220 * Time.unscaledDeltaTime);
            if (!loading && !string.IsNullOrEmpty(next) && !retry.gameObject.activeSelf &&
                (scroll.content.rect.height <= scroll.viewport.rect.height || scroll.verticalNormalizedPosition < .18f))
                Load(false);
        }

        public void CloseBoard()
        {
            version++;
            loading = false;
            next = "";
            firstVisible = -1;
            records.Clear();
            displayed.Clear();
            board.gameObject.SetActive(false);
            spinner.gameObject.SetActive(false);
            retry.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (board) CloseBoard();
            if (nameDialog) CloseName();
        }
    }
}
