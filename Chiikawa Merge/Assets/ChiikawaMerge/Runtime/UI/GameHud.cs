using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UsagiGame
{
    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField, Tooltip("현재 점수 텍스트입니다.")] private TMP_Text scoreText;
        [SerializeField, Tooltip("최고 점수 텍스트입니다.")] private TMP_Text highScoreText;
        [SerializeField, Tooltip("NEXT 드롭 아이템 이미지입니다.")] private Image nextImage;
        [SerializeField, Tooltip("일시정지 패널입니다.")] private GameObject pausePanel;
        [SerializeField, Tooltip("결과 패널입니다.")] private GameObject resultPanel;
        [SerializeField, Tooltip("최종 점수 텍스트입니다.")] private TMP_Text resultScoreText;
        [SerializeField, Tooltip("결과 최고 점수 텍스트입니다.")] private TMP_Text resultHighScoreText;
        [SerializeField, Tooltip("신기록 표시입니다.")] private GameObject newRecordLabel;


        private RankingView ranking;

        private void SetupResultRanking()
        {
            var panel = (RectTransform)resultPanel.transform;
            Place(panel.Find("GAME OVER"), .05f, .91f, .95f, .99f);
            Place(resultScoreText.transform, .06f, .81f, .52f, .91f);
            Place(resultHighScoreText.transform, .52f, .81f, .94f, .91f);
            Place(newRecordLabel.transform, .12f, .70f, .88f, .80f);
            Place(panel.Find("RETRYButton"), .07f, .035f, .48f, .135f);
            Place(panel.Find("TITLEButton"), .52f, .035f, .93f, .135f);
            ranking = RankingView.AttachResult(panel);
        }

        private static void Place(Transform item, float x, float y, float right, float top)
        {
            if (item is not RectTransform rect) return;
            rect.anchorMin = new Vector2(x, y);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void SetScore(int score)
        {
            scoreText.text = $"<size=48%>SCORE</size>\n{score:N0}";
            highScoreText.text = $"<size=48%>BEST SCORE</size>\n{Mathf.Max(LocalSave.HighScore, score):N0}";
        }

        public void SetNext(DropItemDefinition definition)
        {
            nextImage.sprite = definition != null ? definition.Sprite : null;
            nextImage.enabled = definition != null;
        }

        public void ShowPlaying()
        {
            pausePanel.SetActive(false);
            resultPanel.SetActive(false);
        }

        public void ShowPause()
        {
            pausePanel.SetActive(true);
            resultPanel.SetActive(false);
        }

        public void ShowResult(int score, bool newRecord, bool valid = true)
        {
            pausePanel.SetActive(false);
            resultPanel.SetActive(true);
            resultScoreText.text = valid ? $"점수  {score:N0}" : "점수 변조 감지 · 기록 제외";
            resultHighScoreText.text = $"최고 점수  {LocalSave.HighScore:N0}";
            newRecordLabel.SetActive(newRecord);
            if (!ranking) SetupResultRanking();
            ranking.OpenResult();
        }
    }
}
