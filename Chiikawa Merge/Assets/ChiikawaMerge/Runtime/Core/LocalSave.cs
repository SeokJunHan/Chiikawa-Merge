using System;
using UnityEngine;

namespace UsagiGame
{
    public static class LocalSave
    {
        private const string HighScoreKey = "usagi.highScore";
        private const string BgmKey = "usagi.bgm";
        private const string SfxKey = "usagi.sfx";
        private const string VibrationKey = "usagi.vibration";
        private const string BgmTrackKey = "usagi.bgmTrack";
        private const string CurrentGameKey = "usagi.currentGame";

        private static bool resumeRequested;

        public static int HighScore => int.TryParse(ScorePrefs.Read(HighScoreKey, true), out int score) ? score : 0;
        public static bool BgmEnabled { get => GetBool(BgmKey); set => SetBool(BgmKey, value); }
        public static bool SfxEnabled { get => GetBool(SfxKey); set => SetBool(SfxKey, value); }

        public static string SelectedBgmId
        {
            get
            {
                string id = BrowserPrefs.GetString(BgmTrackKey, SoundCatalog.DefaultBgmId);
                return string.IsNullOrEmpty(id) ? SoundCatalog.DefaultBgmId : id;
            }
            set => BrowserPrefs.SetString(BgmTrackKey, string.IsNullOrEmpty(value) ? SoundCatalog.DefaultBgmId : value);
        }
        public static bool VibrationEnabled { get => GetBool(VibrationKey); set => SetBool(VibrationKey, value); }
        public static bool HasCurrentGame => ScorePrefs.HasKey(CurrentGameKey);

        public static bool TrySetHighScore(int score)
        {
            if (score <= HighScore) return false;
            ScorePrefs.Write(HighScoreKey, score.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return true;
        }

        public static void SaveSettings() => BrowserPrefs.Save();

        public static void SaveCurrentGame(GameSaveData data)
        {
            if (data == null) return;
            ScorePrefs.Write(CurrentGameKey, JsonUtility.ToJson(data));
        }

        public static bool TryLoadCurrentGame(out GameSaveData data)
        {
            data = null;
            if (!HasCurrentGame) return false;

            try
            {
                string json = ScorePrefs.Read(CurrentGameKey);
                if (json == null)
                {
                    DeleteCurrentGame();
                    return false;
                }
                // Older saves used this key for the board contents.
                data = JsonUtility.FromJson<GameSaveData>(json.Replace("\"Fruits\":", "\"DropItems\":"));
                return data != null && data.DropItems != null && data.CurrentStage > 0 && data.NextStage > 0;
            }
            catch (Exception)
            {
                DeleteCurrentGame();
                return false;
            }
        }

        public static void DeleteCurrentGame()
        {
            resumeRequested = false;
            ScorePrefs.Delete(CurrentGameKey);
            BrowserPrefs.Save();
        }

        public static void RequestResume() => resumeRequested = true;

        public static bool ConsumeResumeRequest()
        {
            bool requested = resumeRequested;
            resumeRequested = false;
            return requested;
        }

        private static bool GetBool(string key) => BrowserPrefs.GetInt(key, 1) != 0;
        private static void SetBool(string key, bool value) => BrowserPrefs.SetInt(key, value ? 1 : 0);
    }

    [Serializable]
    public sealed class GameSaveData
    {
        public int Score;
        public int CurrentStage;
        public int NextStage;
        // Saves written before this field existed read back as 0, which means the original scale of 1.
        public float DropItemScale;
        public DropItemSaveData[] DropItems = Array.Empty<DropItemSaveData>();

        public float ResolvedDropItemScale => DropItemScale > 0f ? DropItemScale : 1f;
    }

    [Serializable]
    public struct DropItemSaveData
    {
        public int Stage;
        public Vector2 Position;
        public float Rotation;
        public Vector2 Velocity;
        public float AngularVelocity;
        public bool WasFalling;
        public bool HadNoItemContact;
    }
}
