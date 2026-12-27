using Spades.Core;
using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Spades.Runtime
{
    // All continuations run on Unity's synchronization context. A connection owns
    // its cancellation token so a late receive cannot replace a newer match.
    internal sealed class OnlineConnection : IDisposable
    {
        [Serializable] private class Command { public string type; public int version, value; }
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly SemaphoreSlim _send = new SemaphoreSlim(1);
        private readonly string _token = Guid.NewGuid().ToString("N");
        private ClientWebSocket _socket;
        private string _room;
        private float _lastMessage, _ping;
        public event Action<OnlineSnapshot> Received;
        public event Action<string> Status;
        public bool Ready { get; private set; }

        public async Task Run(string origin, string name, int avatar, bool quick, string action, string code)
        {
            var stop = _stop.Token;
            var endpoint = origin.TrimEnd('/').Replace("https://","wss://").Replace("http://","ws://");
            string path = endpoint + "/api/online?mode=" + (quick ? "quick" : "classic") +
                "&avatar=" + avatar + "&name=" + Uri.EscapeDataString(name);
            int failures = 0;
            var buffer = new ArraySegment<byte>(new byte[8192]);
            while (!stop.IsCancellationRequested)
            {
                using var ws = new ClientWebSocket();
                ws.Options.SetRequestHeader("X-Spades-Guest", _token);
                string route = _room == null ? action + "&room=" + code : "resume&room=" + _room;
                try
                {
                    using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop))
                    {
                        deadline.CancelAfter(10000);
                        await ws.ConnectAsync(new Uri(path + "&action=" + route), deadline.Token);
                    }
                    if (stop.IsCancellationRequested) return;
                    // Tick can run after the native socket opens but before ConnectAsync
                    // resumes on Unity's main thread. Publish only after arming the timer.
                    _lastMessage = _ping = Time.realtimeSinceStartup;
                    _socket = ws;
                    using var bytes = new MemoryStream();
                    while (!stop.IsCancellationRequested)
                    {
                        var packet = await ws.ReceiveAsync(buffer,stop);
                        if (packet.MessageType == WebSocketMessageType.Close)
                        {
                            if (packet.CloseStatus != WebSocketCloseStatus.NormalClosure)
                            {
                                if (!stop.IsCancellationRequested)
                                    Debug.LogWarning($"Online socket closed ({packet.CloseStatus}).");
                                break;
                            }
                            if (!stop.IsCancellationRequested) Status?.Invoke("Room closed. Return to the menu.");
                            return;
                        }
                        if (packet.MessageType != WebSocketMessageType.Text || bytes.Length + packet.Count > 262144)
                            throw new InvalidDataException();
                        bytes.Write(buffer.Array,0,packet.Count);
                        if (!packet.EndOfMessage) continue;
                        string json = Encoding.UTF8.GetString(bytes.GetBuffer(),0,(int)bytes.Length);
                        bytes.SetLength(0);
                        if (stop.IsCancellationRequested) return;
                        if (Ready) _lastMessage = Time.realtimeSinceStartup;
                        if (json == "pong") continue;
                        var state = JsonUtility.FromJson<OnlineSnapshot>(json);
                        if (state.type == "state")
                        {
                            _room = state.room;
                            failures = 0;
                            _lastMessage = Time.realtimeSinceStartup;
                            Ready = true;
                        }
                        Received?.Invoke(state);
                    }
                }
                catch (Exception ex) when (ex is WebSocketException || ex is IOException ||
                    ex is OperationCanceledException || ex is ObjectDisposedException)
                {
                    if (stop.IsCancellationRequested) return;
                    string stage = _socket == null ? "handshake" : Ready ? "receive" : "first snapshot";
                    Debug.LogWarning($"Online {stage} failed ({(_room == null ? action : "resume")}, " +
                        $"attempt {failures + 1}): {ex.GetType().Name} / {ex.GetBaseException().GetType().Name}");
                }
                catch (Exception ex)
                {
                    if (!stop.IsCancellationRequested)
                    {
                        Debug.LogException(ex);
                        Status?.Invoke("Unable to load the room. Return to the menu.");
                    }
                    return;
                }
                finally { Ready = false; _socket = null; }
                if (stop.IsCancellationRequested) return;
                if (++failures > (_room == null ? 3 : 5))
                {
                    Status?.Invoke(action == "join" && _room == null
                        ? "Unable to join. Check the code and connection."
                        : "Connection unavailable. Return to the menu.");
                    return;
                }
                Status?.Invoke(_room == null ? "Retrying connection…" : "Reconnecting…");
                try { await Task.Delay(1000 * failures,stop); }
                catch (OperationCanceledException) { return; }
            }
        }

        public void Tick()
        {
            if (_socket?.State != WebSocketState.Open) return;
            float now = Time.realtimeSinceStartup;
            if (now - _lastMessage > 18)
            {
                Debug.LogWarning(Ready ? "Online heartbeat timed out." : "Online first snapshot timed out.");
                _socket.Abort();
            }
            else if (now - _ping > 6)
            {
                _ping = now;
                _ = Write(_socket,"ping");
            }
        }

        public void Send(string type, int version, int value = 0)
        {
            if (Ready) _ = Write(_socket,JsonUtility.ToJson(new Command {type=type, version=version, value=value}));
        }

        private async Task Write(ClientWebSocket socket,string message)
        {
            await _send.WaitAsync();
            try
            {
                if (socket != _socket || socket.State != WebSocketState.Open) return;
                var data = new ArraySegment<byte>(Encoding.UTF8.GetBytes(message));
                await socket.SendAsync(data,WebSocketMessageType.Text,true,_stop.Token);
            }
            catch (Exception ex) when (ex is WebSocketException || ex is InvalidOperationException ||
                ex is OperationCanceledException || ex is IOException) { socket.Abort(); }
            finally { _send.Release(); }
        }

        public void Dispose()
        {
            _stop.Cancel();
            if (_socket?.State == WebSocketState.Open) _socket.Abort();
            _socket = null;
            _stop.Dispose();
        }
    }
}
