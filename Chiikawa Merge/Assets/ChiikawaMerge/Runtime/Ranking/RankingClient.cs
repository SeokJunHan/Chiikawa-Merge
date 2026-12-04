using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace UsagiGame
{
    [Serializable] internal class RankRow { public long id; public int rank; public string nickname; public int score; }
    [Serializable] internal class RankPage { public RankRow[] rows; public RankRow mine; public string next; }
    [Serializable] internal class PlayerReply { public string nickname; public string token; }
    [Serializable] internal class ScoreBody { public int score; }
    [Serializable] internal class NameBody { public string nickname; }

    internal static class RankingClient
    {
        private static string Key(string suffix) => "usagi.ranking." + RankingSettings.Url + "." + suffix;
        internal static string Nickname => BrowserPrefs.GetString(Key("nickname"), "");
        internal static bool Registered => BrowserPrefs.HasKey(Key("token"));

        internal static async Task SaveName(string name)
        {
            bool create = !Registered;
            string tokenKey = Key("token"), nameKey = Key("nickname");
            var json = await Request(create ? "POST" : "PATCH", create ? "/players" : "/me",
                JsonUtility.ToJson(new NameBody { nickname = name.Trim() }));
            var player = JsonUtility.FromJson<PlayerReply>(json);
            if (create) BrowserPrefs.SetString(tokenKey, player.token);
            BrowserPrefs.SetString(nameKey, player.nickname);
            BrowserPrefs.Save();
        }

        internal static void RememberScore(int score)
        {
            string key = Key("pending");
            BrowserPrefs.SetInt(key, Mathf.Max(score, BrowserPrefs.GetInt(key, -1)));
            BrowserPrefs.Save();
        }

        internal static async Task FlushScore()
        {
            string key = Key("pending");
            if (!BrowserPrefs.HasKey(key)) return;
            int score = BrowserPrefs.GetInt(key, -1);
            await Request("POST", "/scores", JsonUtility.ToJson(new ScoreBody { score = score }));
            if (BrowserPrefs.GetInt(key, -1) == score)
            {
                BrowserPrefs.Delete(key);
                BrowserPrefs.Save();
            }
        }

        internal static async Task<RankPage> Fetch(string cursor)
        {
            string query = string.IsNullOrEmpty(cursor) ? "" : "?cursor=" + UnityWebRequest.EscapeURL(cursor);
            return JsonUtility.FromJson<RankPage>(await Request("GET", "/ranking" + query));
        }

        private static async Task<string> Request(string method, string path, string body = null)
        {
            string url = RankingSettings.Url;
            if (!Uri.TryCreate(url, UriKind.Absolute, out var endpoint) ||
                (endpoint.Scheme != "https" && !(endpoint.IsLoopback && endpoint.Scheme == "http")))
                throw new InvalidOperationException("랭킹 서버 주소를 확인해 주세요.");
            using var req = new UnityWebRequest(url + path, method);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.timeout = 15;
            if (body != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            string token = BrowserPrefs.GetString(Key("token"));
            if (token != null) req.SetRequestHeader("Authorization", "Bearer " + token);
            var op = req.SendWebRequest();
            while (!op.isDone) await Awaitable.NextFrameAsync();
            if (req.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException(req.responseCode == 400 ? "입력한 값을 확인해 주세요." :
                    "랭킹 서버에 연결하지 못했어요. 다시 시도해 주세요.");
            return req.downloadHandler.text;
        }
    }
}
