using System.Threading;
using Cysharp.Threading.Tasks;
using GUPS.AntiCheat.Protected;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UsagiGame
{
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField, Tooltip("드롭 아이템 생성기입니다.")] private DropItemSpawner spawner;
        [SerializeField, Tooltip("합체 처리기입니다.")] private MergeResolver mergeResolver;
        [SerializeField, Tooltip("넘침 감지기입니다.")] private OverflowDetector overflowDetector;
        [SerializeField, Tooltip("드롭 입력 처리기입니다.")] private DropController dropController;
        [SerializeField, Tooltip("게임 HUD입니다.")] private GameHud hud;
        [SerializeField, Tooltip("게임오버 줌인 연출입니다.")] private GameOverDirector gameOverDirector;

        public GameState State { get; private set; } = GameState.Ready;
        private bool invalidAward;
        private ProtectedInt32 score;
        private CancellationTokenSource presentationCancellation;
        private int presentationVersion;
        public int Score => score.CheckIntegrity() ? score.Value : 0;

        private void OnEnable()
        {
            mergeResolver.ScoreAwarded += AddScore;
            overflowDetector.Overflowed += OnOverflow;
            spawner.QueueChanged += OnQueueChanged;
            Application.focusChanged += OnFocusChanged;
        }

        private void OnDisable()
        {
            StopPresentation();
            if (spawner != null) spawner.SetPresentationSmoothing(false);
            mergeResolver.ScoreAwarded -= AddScore;
            overflowDetector.Overflowed -= OnOverflow;
            spawner.QueueChanged -= OnQueueChanged;
            Application.focusChanged -= OnFocusChanged;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            if (!spawner.Initialize(mergeResolver))
            {
                enabled = false;
                return;
            }
            if (LocalSave.ConsumeResumeRequest() && LocalSave.TryLoadCurrentGame(out GameSaveData data))
                RestoreGame(data);
            else
                StartGame();
        }

        public void StartGame()
        {
            StopPresentation();
            if (gameOverDirector != null) gameOverDirector.Restore();
            spawner.SetPresentationSmoothing(false);
            LocalSave.DeleteCurrentGame();
            Time.timeScale = 1f;
            invalidAward = false;
            score = 0;
            mergeResolver.ResetResolver();
            overflowDetector.ResetDetector();
            spawner.Clear();
            dropController.ResetController();
            State = GameState.Playing;
            dropController.SetRunning(true);
            overflowDetector.SetRunning(true);
            hud.SetScore(Score);
            hud.SetNext(spawner.Next);
            hud.ShowPlaying();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            dropController.SetRunning(false);
            overflowDetector.SetRunning(false);
            Time.timeScale = 0f;
            hud.ShowPause();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            State = GameState.Playing;
            dropController.SetRunning(true);
            overflowDetector.SetRunning(true);
            hud.ShowPlaying();
        }

        private void OnOverflow(OverflowCause cause)
        {
            if (State == GameState.GameOver) return;
            State = GameState.GameOver;
            SoundManager.PlayGameOver();
            dropController.SetRunning(false);
            overflowDetector.SetRunning(false);
            mergeResolver.SetResolving(false);
            bool valid = !invalidAward && score.CheckIntegrity();
            int finalScore = valid ? score.Value : 0;
            bool newRecord = valid && LocalSave.TrySetHighScore(finalScore);
            if (valid) RankingClient.RememberScore(finalScore);
            LocalSave.DeleteCurrentGame();

            if (gameOverDirector == null || !gameOverDirector.CanPlay)
            {
                Time.timeScale = 0f;
                hud.ShowResult(finalScore, newRecord, valid);
                return;
            }

            int version = BeginPresentation();
            Time.timeScale = gameOverDirector.SlowTimeScale;
            spawner.SetPresentationSmoothing(true);
            PlayGameOver(cause, version, finalScore, newRecord, valid);
        }

        private async UniTaskVoid PlayGameOver(OverflowCause cause, int version, int finalScore, bool newRecord, bool valid)
        {
            try
            {
                await gameOverDirector.Play(cause, presentationCancellation.Token);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }

            if (this == null || version != presentationVersion || State != GameState.GameOver) return;
            spawner.SetPresentationSmoothing(false);
            Time.timeScale = 0f;
            hud.ShowResult(finalScore, newRecord, valid);
        }

        private int BeginPresentation()
        {
            StopPresentation();
            presentationVersion++;
            presentationCancellation = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            return presentationVersion;
        }

        private void StopPresentation()
        {
            presentationVersion++;
            if (presentationCancellation == null) return;
            presentationCancellation.Cancel();
            presentationCancellation.Dispose();
            presentationCancellation = null;
        }

        public void GoToTitle()
        {
            SaveCurrentGame();
            Time.timeScale = 1f;
            SceneManager.LoadScene("TitleScene");
        }

        private void AddScore(int value)
        {
            if (value < 0) invalidAward = true;
            if (invalidAward || !score.CheckIntegrity()) return;
            SetScore((int)System.Math.Min((long)score.Value + value, int.MaxValue));
        }

#if UNITY_EDITOR
        public bool CanForceGameOverForEditor
        {
            get
            {
                if (!Application.isPlaying || !isActiveAndEnabled || State != GameState.Playing) return false;
                DropItemActor last = spawner != null ? spawner.LastDropped : null;
                return overflowDetector != null && last != null && !last.IsConsumed;
            }
        }

        public void ForceGameOverForEditor()
        {
            if (!CanForceGameOverForEditor) return;
            overflowDetector.ForceOverflow(spawner.LastDropped);
        }

        public void SetScoreForEditor(int value)
        {
            if (Application.isPlaying && isActiveAndEnabled && State == GameState.Playing && value >= 0)
                SetScore(value);
        }
#endif

        private void SetScore(int value)
        {
            score = value;
            hud.SetScore(Score);
        }

        private void OnQueueChanged(DropItemDefinition current, DropItemDefinition next) => hud.SetNext(next);
        private void RestoreGame(GameSaveData data)
        {
            Time.timeScale = 1f;
            score = Mathf.Max(0, data.Score);
            mergeResolver.ResetResolver();
            overflowDetector.ResetDetector();
            dropController.ResetController();
            if (!spawner.Restore(data, mergeResolver.PhysicsStep))
            {
                StartGame();
                return;
            }
            State = GameState.Playing;
            dropController.SetRunning(true);
            overflowDetector.SetRunning(true);
            hud.SetScore(Score);
            hud.SetNext(spawner.Next);
            hud.ShowPlaying();
        }

        private void SaveCurrentGame()
        {
            if (State != GameState.Playing && State != GameState.Paused) return;

            if (invalidAward || !score.CheckIntegrity())
            {
                LocalSave.DeleteCurrentGame();
                return;
            }

            var dropItems = new DropItemSaveData[spawner.Active.Count];
            for (int i = 0; i < dropItems.Length; i++)
            {
                DropItemActor actor = spawner.Active[i];
                dropItems[i] = new DropItemSaveData
                {
                    Stage = actor.Definition.Stage,
                    Position = actor.transform.position,
                    Rotation = actor.transform.eulerAngles.z,
                    Velocity = actor.Body.linearVelocity,
                    WasFalling = !actor.HasSettled,
                    HadNoItemContact = !actor.HasTouchedDropItem,
                    AngularVelocity = actor.Body.angularVelocity
                };
            }

            LocalSave.SaveCurrentGame(new GameSaveData
            {
                Score = Score,
                CurrentStage = spawner.Current.Stage,
                NextStage = spawner.Next.Stage,
                DropItemScale = spawner.ItemScale,
                DropItems = dropItems
            });
        }

        private void OnFocusChanged(bool focused)
        {
            if (focused) return;
            dropController.CancelDrag();
            SaveCurrentGame();
        }
    }
}
