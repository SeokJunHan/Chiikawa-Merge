using UnityEngine;

namespace UsagiGame
{
    public sealed class RankingSettings : ScriptableObject
    {
        public string productionUrl = "";
        public Font nicknameFont;
        public static RankingSettings Current => Resources.Load<RankingSettings>("RankingSettings");
        public static string Url
        {
            get
            {
#if UNITY_EDITOR
                if (!UnityEditor.EditorPrefs.GetBool("ChiikawaMerge.Ranking.UseProduction", false))
                    return UnityEditor.EditorPrefs.GetString("ChiikawaMerge.Ranking.LocalUrl", "http://127.0.0.1:8787").TrimEnd('/');
#endif
                return (Current.productionUrl ?? "").Trim().TrimEnd('/');
            }
        }
    }
}
