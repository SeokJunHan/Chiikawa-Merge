using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Process = System.Diagnostics.Process;

namespace UsagiGame.Editor
{
    public sealed class RankingServerWindow : EditorWindow
    {
        private static Process command, server;
        private static readonly ConcurrentQueue<string> Output = new();
        private static string status = "";
        private static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../../leaderboard"));
        private static bool Running(Process p) => p != null && !p.HasExited;
        private static readonly List<Action> Pending = new();

        [MenuItem("Tools/Chiikawa Merge/Ranking Server")]
        private static void Open() => GetWindow<RankingServerWindow>("Ranking Server");

        private const string ServerPid = "ChiikawaMerge.Ranking.ServerPid";
        private const string ServerStart = "ChiikawaMerge.Ranking.ServerStart";

        [InitializeOnLoadMethod]
        private static void Init()
        {
            int pid = SessionState.GetInt(ServerPid, 0);
            if (pid > 0)
            {
                try
                {
                    var existing = Process.GetProcessById(pid);
                    if (existing.StartTime.ToUniversalTime().Ticks.ToString() == SessionState.GetString(ServerStart, ""))
                        server = existing;
                    else existing.Dispose();
                }
                catch (ArgumentException) { /* The local server exited before the reload. */ }
            }
            // Entering Play Mode reloads this assembly. Keep the server alive across that boundary.
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
            EditorApplication.quitting += Shutdown;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            while (Output.TryDequeue(out string line)) status = line;
            if (command == null || !command.HasExited) return;
            int code = command.ExitCode;
            command.Dispose();
            command = null;
            if (code != 0) { Pending.Clear(); status = $"설정 실패 ({code})  " + status; return; }
            if (Pending.Count > 0)
            {
                Action next = Pending[0];
                Pending.RemoveAt(0);
                next();
            }
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var settings = RankingSettings.Current;
            if (!settings) { EditorGUILayout.HelpBox("RankingSettings 에셋이 필요합니다.", MessageType.Error); return; }
            const string remoteKey = "ChiikawaMerge.Ranking.UseProduction";
            const string localKey = "ChiikawaMerge.Ranking.LocalUrl";
            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                bool remote = EditorPrefs.GetBool(remoteKey);
                bool selected = EditorGUILayout.Popup("Play Mode 서버", remote ? 1 : 0, new[] {"로컬 D1", "운영 Worker"}) == 1;
                if (remote != selected) EditorPrefs.SetBool(remoteKey, selected);
                string local = EditorPrefs.GetString(localKey, "http://127.0.0.1:8787");
                string edited = EditorGUILayout.DelayedTextField("로컬 주소", local);
                if (local != edited) EditorPrefs.SetString(localKey, edited.Trim());
                string url = EditorGUILayout.DelayedTextField("운영 HTTPS 주소", settings.productionUrl);
                if (url != settings.productionUrl)
                {
                    Undo.RecordObject(settings, "Ranking server address");
                    settings.productionUrl = url.Trim();
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                }
            }
            EditorGUILayout.HelpBox("로컬 시작은 Node.js와 npm을 사용합니다. 운영 주소는 WebGL 빌드에 포함됩니다.", MessageType.Info);
            using (new EditorGUI.DisabledScope(command != null || Running(server)))
                if (GUILayout.Button("로컬 D1 준비 및 Worker 시작")) StartLocal();
            using (new EditorGUI.DisabledScope(!Running(server)))
                if (GUILayout.Button("로컬 Worker 중지")) Shutdown();
            if (GUILayout.Button("선택한 서버 연결 확인")) Check();
            EditorGUILayout.HelpBox(status.Length == 0 ? "대기 중" : status, MessageType.None);
        }

        private static void StartLocal()
        {
            string local = EditorPrefs.GetString("ChiikawaMerge.Ranking.LocalUrl", "http://127.0.0.1:8787");
            if (!Uri.TryCreate(local, UriKind.Absolute, out var uri) || uri.Scheme != "http" ||
                !uri.IsLoopback || uri.AbsolutePath != "/" || uri.Query.Length != 0)
            { status = "http://127.0.0.1:포트 형식의 로컬 주소를 입력해 주세요."; return; }
            if (!File.Exists(Path.Combine(Folder, "package-lock.json"))) { status = "저장소의 leaderboard 폴더를 찾을 수 없습니다."; return; }
            string cli = "\"node_modules/wrangler/bin/wrangler.js\" ";
            Pending.Clear();
            Pending.Add(() => { status = "로컬 D1 스키마 적용 중"; command = Run("node", cli + "d1 migrations apply DB --local"); });
            Pending.Add(() =>
            {
                status = "Worker 시작 중";
                server = Run("node", cli + "dev --local --ip " + uri.Host + " --port " + uri.Port, false);
                if (!Running(server)) return;
                SessionState.SetInt(ServerPid, server.Id);
                SessionState.SetString(ServerStart, server.StartTime.ToUniversalTime().Ticks.ToString());
                status = "Worker 시작 요청 완료. 연결 확인으로 준비 상태를 확인하세요.";
            });
            if (!File.Exists(Path.Combine(Folder, "node_modules/wrangler/bin/wrangler.js")))
            {
                status = "npm ci 실행 중";
#if UNITY_EDITOR_WIN
                command = Run("cmd.exe", "/d /c npm.cmd ci --no-audit --no-fund");
#else
                command = Run("npm", "ci --no-audit --no-fund");
#endif
            }
            else { var migrate = Pending[0]; Pending.RemoveAt(0); migrate(); }
        }

        private static Process Run(string file, string args, bool capture = true)
        {
            var p = new Process { StartInfo = new ProcessStartInfo(file, args)
            {
                WorkingDirectory = Folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = capture, RedirectStandardError = capture, RedirectStandardInput = capture
            }};
            p.StartInfo.EnvironmentVariables["CI"] = "1";
            p.StartInfo.EnvironmentVariables["WRANGLER_SEND_METRICS"] = "false";
            DataReceivedEventHandler log = (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Output.Enqueue(e.Data); };
            p.OutputDataReceived += log;
            p.ErrorDataReceived += log;
            try
            {
                p.Start();
                if (capture) { p.BeginOutputReadLine(); p.BeginErrorReadLine(); }
                return p;
            }
            catch (Exception e) { p.Dispose(); Pending.Clear(); status = "실행 실패: " + e.Message; return null; }
        }

        private static void BeforeReload()
        {
            server?.Dispose();
            server = null;
            StopProcesses(false);
        }

        private static void Shutdown() => StopProcesses(true);

        private static void StopProcesses(bool forgetServer)
        {
            if (forgetServer)
            {
                SessionState.EraseInt(ServerPid);
                SessionState.EraseString(ServerStart);
            }
            Pending.Clear();
            foreach (var p in new[] { command, server }.Where(p => p != null))
            {
                if (Running(p))
                {
#if UNITY_EDITOR_WIN
                    using var kill = Process.Start(new ProcessStartInfo("taskkill", "/T /F /PID " + p.Id)
                        { UseShellExecute = false, CreateNoWindow = true });
                    kill?.WaitForExit(3000);
#else
                    p.Kill();
#endif
                }
                p.Dispose();
            }
            server = command = null;
            status = "로컬 Worker 중지";
        }

        private static void Check()
        {
            if (!Uri.TryCreate(RankingSettings.Url, UriKind.Absolute, out var url) ||
                (url.Scheme != "https" && !(url.IsLoopback && url.Scheme == "http")))
            { status = "서버 주소를 먼저 설정해 주세요."; return; }
            var request = UnityWebRequest.Get(RankingSettings.Url + "/health");
            request.timeout = 8;
            status = "연결 확인 중";
            request.SendWebRequest().completed += _ =>
            {
                status = request.result == UnityWebRequest.Result.Success && request.downloadHandler.text.Contains("\"ok\":true")
                    ? "Worker 및 D1 연결 확인" : "연결 실패: " + (request.error ?? "응답 확인 필요");
                request.Dispose();
            };
        }
    }
}
