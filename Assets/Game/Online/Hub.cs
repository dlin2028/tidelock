using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Tide
{
    public static class Hub
    {
        public const string LocalUrl = "http://127.0.0.1:8741";
        public static readonly string PublicUrl = ReadPublicUrl();
        public static string Url = InitialUrl();
        public static string Name = PlayerPrefs.GetString("Tide.Hub.Name", "Commander");

        internal static string ServicesDirectory
        {
            get
            {
                string root = Path.GetDirectoryName(Application.dataPath);
                if (Application.platform == RuntimePlatform.OSXPlayer) root = Path.GetDirectoryName(root);
                return Path.Combine(root, "Services");
            }
        }

        static string ReadPublicUrl()
        {
            try
            {
                var path = Path.Combine(ServicesDirectory, "relay-url.txt");
                if (!File.Exists(path)) return "";
                var address = File.ReadAllText(path).Trim();
                if (Uri.TryCreate(address, UriKind.Absolute, out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 &&
                    uri.Query.Length == 0 && uri.Fragment.Length == 0)
                    return uri.AbsoluteUri.TrimEnd('/');
                Debug.LogWarning("Expected an HTTPS relay address in Services/relay-url.txt.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Cannot read the public relay address. " + e.Message);
            }
            return "";
        }

        static string InitialUrl()
        {
            string saved = PlayerPrefs.GetString("Tide.Hub.Url", LocalUrl);
            string previous = PlayerPrefs.GetString("Tide.Hub.Public", "");
            if (PublicUrl.Length > 0 && (saved == previous || saved == LocalUrl && previous.Length == 0))
                return PublicUrl;
            return saved;
        }

        sealed class Request
        {
            public UnityWebRequest Web;
            public Action<string> Success, Fail;
            public string Error;
        }

        static readonly List<Request> Pending = new List<Request>();

        public static void Get(string path, Action<string> success, Action<string> fail)
        {
            Send(Url, path, null, success, fail);
        }

        public static void Post(string path, string json, Action<string> success, Action<string> fail)
        {
            Send(Url, path, json ?? "{}", success, fail);
        }

        internal static void Send(string endpoint, string path, string data, Action<string> success, Action<string> fail,
            string bearer = null)
        {
            var request = new Request { Success = success, Fail = fail };
            try
            {
                if (!Uri.TryCreate(endpoint?.Trim(), UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                    uri.UserInfo.Length != 0 || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
                    throw new ArgumentException("Enter a valid HTTP or HTTPS server address.");
                var target = uri.AbsoluteUri.TrimEnd('/') + "/" + path.TrimStart('/');
                request.Web = data == null ? UnityWebRequest.Get(target) : new UnityWebRequest(target, "POST")
                {
                    uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(data)),
                    downloadHandler = new DownloadHandlerBuffer()
                };
                if (data != null) request.Web.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                request.Web.SetRequestHeader("X-Tidelock-Version", Tape.CurrentVersion.ToString(CultureInfo.InvariantCulture));
                if (!string.IsNullOrEmpty(bearer)) request.Web.SetRequestHeader("Authorization", "Bearer " + bearer);
                // The shared service may have to wake up on the first visit.
                request.Web.timeout = uri.Scheme == Uri.UriSchemeHttps &&
                    (path == "/v1/session" || path == "/v1/rooms" || path == "/v1/rankings") ? 20 : 6;
                request.Web.redirectLimit = 0;
                request.Web.SendWebRequest();
            }
            catch (Exception e)
            {
                request.Web?.Dispose();
                request.Web = null;
                request.Error = e.Message;
            }
            Pending.Add(request);
        }

        public static void Pump()
        {
            for (int i = Pending.Count - 1; i >= 0; i--)
            {
                var request = Pending[i];
                if (request.Web != null && !request.Web.isDone) continue;
                Pending.RemoveAt(i);
                try
                {
                    if (request.Error != null)
                    {
                        request.Fail?.Invoke(request.Error);
                        continue;
                    }
                    var web = request.Web;
                    var body = web.downloadHandler?.text;
                    if (web.result == UnityWebRequest.Result.Success) request.Success?.Invoke(body);
                    else request.Fail?.Invoke(string.IsNullOrWhiteSpace(body) ? web.error : body);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                finally
                {
                    request.Web?.Dispose();
                }
            }
        }

        internal static void SaveSettings()
        {
            PlayerPrefs.SetString("Tide.Hub.Url", Url);
            PlayerPrefs.SetString("Tide.Hub.Public", PublicUrl);
            PlayerPrefs.SetString("Tide.Hub.Name", Name);
            PlayerPrefs.Save();
        }
    }
}
