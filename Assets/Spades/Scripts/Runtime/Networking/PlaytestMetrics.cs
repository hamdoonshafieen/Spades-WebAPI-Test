using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Spades.Runtime
{
    // One random session per launch. No player name, seed, card history or device ID.
    internal sealed class PlaytestMetrics
    {
        [Serializable]
        private sealed class Sample
        {
            public string sessionId, matchId, mode, outcome;
            public int durationMs, timeouts;
            public int firstActionMs = -1;
            public int firstBidMs = -1, firstCardMs = -1;
            public bool rematch;
        }

        private SpadesApiClient _host;
        private string _session;
        private Sample _sample;
        private double _start;

        public void Enable(SpadesApiClient host)
        {
            _host = host;
            _session = Guid.NewGuid().ToString("N");
        }

        private int Elapsed => (int)((Time.timeAsDouble - _start) * 1000);

        public void Start(bool quick)
        {
            if (!_host) return;
            if (_sample?.outcome == "complete")
            {
                _sample.rematch = true;
                Send();
            }
            _start = Time.timeAsDouble;
            _sample = new Sample
            {
                sessionId = _session, matchId = Guid.NewGuid().ToString("N"),
                mode = quick ? "quick" : "classic", outcome = "started"
            };
            Send();
        }

        public void Bid(float seconds)
        {
            if (_sample == null) return;
            if (_sample.firstActionMs < 0) _sample.firstActionMs = Elapsed;
            if (_sample.firstBidMs < 0)
                _sample.firstBidMs = Mathf.Max(0, Mathf.RoundToInt(seconds * 1000));
        }

        public void Card()
        {
            if (_sample == null) return;
            if (_sample.firstActionMs < 0) _sample.firstActionMs = Elapsed;
            if (_sample.firstCardMs < 0) _sample.firstCardMs = Elapsed;
        }

        public void Timeout()
        {
            if (_sample != null) _sample.timeouts++;
        }

        public void Finish(bool completed)
        {
            if (_sample == null) return;
            if (_sample.outcome == "started")
            {
                _sample.durationMs = Elapsed;
                _sample.outcome = completed ? "complete" : "abandoned";
                Send();
            }
            if (!completed) _sample = null;
        }

        // Serialize before yielding. Late packets cannot overwrite newer outcomes in D1.
        private void Send() => _host.StartCoroutine(Post(_host.BaseUrl.TrimEnd('/') + "/api/playtests",
            JsonUtility.ToJson(_sample)));

        private static IEnumerator Post(string url, string json)
        {
            using var request = UnityWebRequest.Post(url, json, "application/json");
            request.timeout = 5;
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
                Debug.LogWarning($"Playtest sample skipped ({request.responseCode}).");
        }
    }
}
