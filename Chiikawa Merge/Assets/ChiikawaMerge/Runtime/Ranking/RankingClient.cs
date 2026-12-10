using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace UsagiGame
{
    [Serializable] internal class RankRow { public long id; public int rank; public string nickname; public int score; }
    [Serializable] internal class RankPage { public RankRow[] rows; public RankRow mine; public string next; }
    [Serializable] internal class PlayerReply { public string nickname; public string token; }
    [Serializable] internal class ScoreBody { public string id; public int score; }
    [Serializable] internal class ScoreQueue { public List<ScoreBody> items = new(); }
    [Serializable] internal class ScoreSession { public long playerId, submitCount; public string scoreKey; }
    [Serializable] internal class ScoreReceipt { public long submitCount; }
    [Serializable] internal class ScorePacket { public long playerId, sequence; public string packet, tag; }
    [Serializable] internal class NameBody { public string nickname; }

    internal static class RankingClient
    {
        private static string Key(string suffix) => "usagi.ranking." + RankingSettings.Url + "." + suffix;
        internal static string Nickname => BrowserPrefs.GetString(Key("nickname"), "");
        internal static bool Registered => BrowserPrefs.HasKey(Key("token"));
        private static Task<ScoreSession> session;
        private static string sessionToken;
        private static Task flushing;

        internal static Task<ScoreSession> StartSession()
        {
            string token = BrowserPrefs.GetString(Key("token"));
            if (session == null || session.IsFaulted || token != sessionToken)
            {
                sessionToken = token;
                session = LoadSession();
            }
            return session;
        }

        private static async Task<ScoreSession> LoadSession()
        {
            return JsonUtility.FromJson<ScoreSession>(await Request("GET", "/me"));
        }

        internal static async UniTask SaveName(string name)
        {
            bool create = !Registered;
            string tokenKey = Key("token"), nameKey = Key("nickname");
            var json = await Request(create ? "POST" : "PATCH", create ? "/players" : "/me",
                JsonUtility.ToJson(new NameBody { nickname = name.Trim() }));
            var player = JsonUtility.FromJson<PlayerReply>(json);
            if (create) BrowserPrefs.SetString(tokenKey, player.token);
            BrowserPrefs.SetString(nameKey, player.nickname);
            BrowserPrefs.Save();
            if (create) _ = StartSession();
        }

        private static ScoreQueue ReadQueue()
        {
            var queue = JsonUtility.FromJson<ScoreQueue>(ScorePrefs.Read(Key("scoreQueue")) ?? "{}");
            queue.items ??= new List<ScoreBody>();
            if (BrowserPrefs.HasKey(Key("pending")))
            {
                queue.items.Add(NewScore(BrowserPrefs.GetInt(Key("pending"), 0)));
                SaveQueue(queue);
                BrowserPrefs.Delete(Key("pending"));
                BrowserPrefs.Save();
            }
            return queue;
        }

        private static ScoreBody NewScore(int score) => new() { id = Guid.NewGuid().ToString("N"), score = score };

        private static void SaveQueue(ScoreQueue queue)
        {
            ScorePrefs.Write(Key("scoreQueue"), JsonUtility.ToJson(queue));
        }

        internal static void RememberScore(int score)
        {
            var queue = ReadQueue();
            queue.items.Add(NewScore(score));
            SaveQueue(queue);
        }

        internal static Task FlushScore()
        {
            if (flushing == null || flushing.IsCompleted) flushing = SendQueued();
            return flushing;
        }

        private static async Task SendQueued()
        {
            while (ReadQueue().items.Count > 0)
            {
                string sentId;
                for (int attempt = 0; ; attempt++)
                {
                    var state = await StartSession();
                    var items = ReadQueue().items;
                    if (items.Count == 0) return;
                    sentId = items[0].id;
                    var body = JsonUtility.ToJson(EncryptScore(state, items[0]));
                    try
                    {
                        string reply = await Request("POST", "/scores", body);
                        state.submitCount = JsonUtility.FromJson<ScoreReceipt>(reply).submitCount;
                        break;
                    }
                    catch (SubmissionConflict) when (attempt == 0) { session = null; }
                }
                var queue = ReadQueue();
                queue.items.RemoveAll(s => s.id == sentId);
                SaveQueue(queue);
            }
        }

        private sealed class SubmissionConflict : Exception
        {
            public SubmissionConflict() : base("제출 순번이 변경되었어요. 다시 시도해 주세요.") { }
        }

        private static ScorePacket EncryptScore(ScoreSession state, ScoreBody score)
        {
            long sequence = state.submitCount + 1;
            byte[] root = new byte[32];
            for (int i = 0; i < root.Length; i++)
                root[i] = Convert.ToByte(state.scoreKey.Substring(2 * i, 2), 16);
            using var derive = new HMACSHA512(root);
            byte[] keys = derive.ComputeHash(Encoding.ASCII.GetBytes("score-v1/" + sequence.ToString(CultureInfo.InvariantCulture)));
            using var aes = new AesManaged();
            aes.Key = keys.Take(32).ToArray();
            aes.GenerateIV();
            using var encryptor = aes.CreateEncryptor();
            byte[] plain = Encoding.UTF8.GetBytes(JsonUtility.ToJson(score));
            byte[] bytes = aes.IV.Concat(encryptor.TransformFinalBlock(plain, 0, plain.Length)).ToArray();
            using var mac = new HMACSHA256(keys.Skip(32).ToArray());
            return new ScorePacket { playerId = state.playerId, sequence = sequence,
                packet = Convert.ToBase64String(bytes), tag = Convert.ToBase64String(mac.ComputeHash(bytes)) };
        }

        internal static async UniTask<RankPage> Fetch(string cursor)
        {
            string query = string.IsNullOrEmpty(cursor) ? "" : "?cursor=" + UnityWebRequest.EscapeURL(cursor);
            return JsonUtility.FromJson<RankPage>(await Request("GET", "/ranking" + query));
        }

        private static async UniTask<string> Request(string method, string path, string body = null)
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
            if (token != null && path != "/scores") req.SetRequestHeader("Authorization", "Bearer " + token);
            await Awaitable.FromAsyncOperation(req.SendWebRequest());
            if (req.responseCode == 409) throw new SubmissionConflict();
            if (req.result != UnityWebRequest.Result.Success)
                throw new InvalidOperationException(req.responseCode == 400 ? "입력한 값을 확인해 주세요." :
                    "랭킹 서버에 연결하지 못했어요. 다시 시도해 주세요.");
            return req.downloadHandler.text;
        }
    }
}
