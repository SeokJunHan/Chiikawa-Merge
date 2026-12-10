using System;
using UnityEngine;

namespace UsagiGame
{
    [Serializable]
    public struct BgmTrack
    {
        [SerializeField, Tooltip("저장과 선택에 쓰는 고유 ID입니다. 출시 후에는 바꾸지 마세요.")]
        private string id;

        [SerializeField, Tooltip("이 ID로 재생할 BGM 클립입니다.")]
        private AudioClip clip;

        public string Id => id;
        public AudioClip Clip => clip;
    }

    [CreateAssetMenu(menuName = "Chiikawa Merge/Sound Catalog")]
    public sealed class SoundCatalog : ScriptableObject
    {
        public const string DefaultBgmId = "Pajama_parties_no_uta";

        [SerializeField, Tooltip("첫 항목이 기본 BGM입니다. 저장된 선택이 없으면 이 곡을 재생합니다.")]
        private BgmTrack[] tracks = Array.Empty<BgmTrack>();

        [SerializeField, Tooltip("드롭이 성공한 순간 재생하는 효과음입니다.")]
        private AudioClip dropClip;

        [SerializeField, Tooltip("같은 단계가 합체될 때 재생하는 효과음입니다.")]
        private AudioClip mergeClip;

        [SerializeField, Tooltip("UI 버튼을 누를 때 재생하는 효과음입니다.")]
        private AudioClip buttonClip;

        [SerializeField, Tooltip("게임오버가 시작될 때 재생하는 효과음입니다.")]
        private AudioClip gameOverClip;

        [SerializeField, Range(0f, 1f), Tooltip("BGM AudioSource에 적용하는 볼륨입니다.")]
        private float bgmVolume = 0.45f;

        [SerializeField, Range(0f, 1f), Tooltip("효과음 PlayOneShot에 곱하는 볼륨입니다.")]
        private float sfxVolume = 0.8f;

        public AudioClip DropClip => dropClip;
        public AudioClip MergeClip => mergeClip;
        public AudioClip ButtonClip => buttonClip;
        public AudioClip GameOverClip => gameOverClip;
        public float BgmVolume => bgmVolume;
        public float SfxVolume => sfxVolume;

        public AudioClip SelectedClip
        {
            get
            {
                string id = LocalSave.SelectedBgmId;
                for (int i = 0; i < tracks.Length; i++)
                {
                    if (tracks[i].Clip != null && tracks[i].Id == id)
                        return tracks[i].Clip;
                }

                return tracks.Length > 0 ? tracks[0].Clip : null;
            }
        }

        public bool Select(int index)
        {
            if ((uint)index >= (uint)tracks.Length) return false;
            string id = tracks[index].Id;
            if (string.IsNullOrEmpty(id) || tracks[index].Clip == null) return false;
            LocalSave.SelectedBgmId = id;
            LocalSave.SaveSettings();
            return true;
        }
    }
}
