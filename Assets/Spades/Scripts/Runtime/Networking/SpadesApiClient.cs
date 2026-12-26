using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Spades.Runtime
{
    /// <summary>
    /// UnityWebRequest client for the Cloudflare Worker + D1 Spades API.
    /// Provides loading state, timeout, retry with backoff, and zero embedded secrets.
    /// </summary>
    public sealed class SpadesApiClient : MonoBehaviour
    {
        [Tooltip("Base URL of your deployed Cloudflare Worker (no trailing slash). Leave empty if not yet deployed.")]
        [SerializeField] private string _baseUrl = "";

        [SerializeField] private int _timeoutSeconds = 8;
        [SerializeField] private int _maxRetries = 2;
        [SerializeField] private float _initialRetryDelaySeconds = 0.75f;

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_baseUrl);
        public bool IsBusy { get; private set; }
        public string BaseUrl => _baseUrl;

        public event Action<bool> OnBusyChanged;

        public void SetBaseUrl(string url)
        {
            _baseUrl = string.IsNullOrWhiteSpace(url) ? "" : url.Trim().TrimEnd('/');
        }

        public void FetchLeaderboard(Action<LeaderboardEntryDto[]> onSuccess, Action<string> onError, string onlineMode = null)
        {
            if (!IsConfigured)
            {
                onError?.Invoke("Leaderboard API URL is not configured.");
                return;
            }

            StartCoroutine(FetchLeaderboardRoutine(onSuccess, onError, onlineMode));
        }

        public void SubmitMatch(MatchSubmissionRequest request, Action<MatchSubmissionResponse> onSuccess, Action<string> onError)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (!IsConfigured)
            {
                onError?.Invoke("Leaderboard API URL is not configured.");
                return;
            }

            StartCoroutine(SubmitMatchRoutine(request, onSuccess, onError));
        }

        private static T ParseResponse<T>(string body) where T : class
        {
            try { return JsonUtility.FromJson<T>(body); }
            catch (ArgumentException) { return null; }
        }

        private IEnumerator FetchLeaderboardRoutine(Action<LeaderboardEntryDto[]> onSuccess, Action<string> onError, string onlineMode = null)
        {
            string url = $"{_baseUrl.TrimEnd('/')}/api/leaderboard";
            if (onlineMode != null) url += "?online=" + onlineMode;
            string responseBody = null;
            string errorMessage = null;

            yield return SendWithRetry(
                () => UnityWebRequest.Get(url),
                body => responseBody = body,
                err => errorMessage = err);

            if (errorMessage != null)
            {
                onError?.Invoke(errorMessage);
                yield break;
            }

            LeaderboardResponse parsed = ParseResponse<LeaderboardResponse>(responseBody);
            if (parsed?.entries == null)
            {
                onError?.Invoke("Invalid leaderboard response from server.");
                yield break;
            }

            onSuccess?.Invoke(parsed.entries);
        }

        private IEnumerator SubmitMatchRoutine(
            MatchSubmissionRequest request,
            Action<MatchSubmissionResponse> onSuccess,
            Action<string> onError)
        {
            string url = $"{_baseUrl.TrimEnd('/')}/api/matches";
            string json = JsonUtility.ToJson(request);
            byte[] bodyBytes = Encoding.UTF8.GetBytes(json);

            string responseBody = null;
            string errorMessage = null;

            yield return SendWithRetry(
                () =>
                {
                    var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
                    req.uploadHandler = new UploadHandlerRaw(bodyBytes);
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("Content-Type", "application/json");
                    return req;
                },
                body => responseBody = body,
                err => errorMessage = err);

            if (errorMessage != null)
            {
                onError?.Invoke(errorMessage);
                yield break;
            }

            MatchSubmissionResponse parsed = ParseResponse<MatchSubmissionResponse>(responseBody);
            if (parsed == null || !parsed.ok)
            {
                onError?.Invoke(parsed?.error ?? "Server rejected match submission.");
                yield break;
            }

            onSuccess?.Invoke(parsed);
        }

        private IEnumerator SendWithRetry(
            Func<UnityWebRequest> createRequest,
            Action<string> onSuccess,
            Action<string> onError)
        {
            SetBusy(true);
            float retryDelay = _initialRetryDelaySeconds;
            string lastError = "Network request failed.";

            for (int attempt = 0; attempt <= _maxRetries; attempt++)
            {
                using (UnityWebRequest req = createRequest())
                {
                    req.timeout = _timeoutSeconds;
                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        SetBusy(false);
                        onSuccess?.Invoke(req.downloadHandler.text);
                        yield break;
                    }

                    long code = req.responseCode;
                    string serverErr = TryExtractError(req.downloadHandler?.text);
                    lastError = !string.IsNullOrEmpty(serverErr)
                        ? serverErr
                        : $"{req.error} (HTTP {code})";

                    // Do not retry client validation errors (4xx except 408/429).
                    bool retryable = code == 0 || code == 408 || code == 429 || code >= 500;
                    if (!retryable || attempt == _maxRetries)
                        break;
                }

                yield return new WaitForSecondsRealtime(retryDelay);
                retryDelay *= 1.8f;
            }

            SetBusy(false);
            onError?.Invoke(lastError);
        }

        private void SetBusy(bool busy)
        {
            if (IsBusy == busy) return;
            IsBusy = busy;
            OnBusyChanged?.Invoke(busy);
        }

        private static string TryExtractError(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return null;
            try
            {
                var err = JsonUtility.FromJson<ApiErrorResponse>(body);
                return err?.error;
            }
            catch
            {
                return null;
            }
        }
    }
}
