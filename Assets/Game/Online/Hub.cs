using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace Tide
{
    public static class Hub
    {
        public const string DefaultUrl = "http://127.0.0.1:8741";
        public static string Url = PlayerPrefs.GetString("Tide.Hub.Url", DefaultUrl);
        public static string Name = PlayerPrefs.GetString("Tide.Hub.Name", "Commander");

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

        internal static void Send(string endpoint, string path, string data, Action<string> success, Action<string> fail)
        {
            var request = new Request { Success = success, Fail = fail };
            try
            {
                if (!Uri.TryCreate(endpoint?.Trim(), UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                    !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
                    throw new ArgumentException("Enter a valid HTTP or HTTPS server address.");
                var target = uri.AbsoluteUri.TrimEnd('/') + "/" + path.TrimStart('/');
                request.Web = data == null ? UnityWebRequest.Get(target) : new UnityWebRequest(target, "POST")
                {
                    uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(data)),
                    downloadHandler = new DownloadHandlerBuffer()
                };
                if (data != null) request.Web.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                request.Web.timeout = 6;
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
            PlayerPrefs.SetString("Tide.Hub.Name", Name);
            PlayerPrefs.Save();
        }
    }
}
