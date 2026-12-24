using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MoonCellLEDInput
{
    /// <summary>
    /// The Fortal Floor Bridge's local HTTP settings API (same host and port as its
    /// WebSocket). Used for one thing: the bridge binds the floor's UDP port once and never
    /// retries, so if this game held the port when the bridge started, the bridge stays
    /// deaf. After the game lets go of the port, <see cref="RebindUdpIfBlockedAsync"/> asks
    /// <c>/api/state</c> for a UDP error and, if there is one, re-posts the bridge's own
    /// settings unchanged (<c>POST /api/config {}</c>), which makes it bind again.
    /// </summary>
    public sealed class FloorBridgeApi : IDisposable
    {
        const string StatePath = "/api/state";
        const string ConfigPath = "/api/config";
        const string UnchangedConfigJson = "{}";
        const string JsonContentType = "application/json";
        const string WebSocketScheme = "ws";
        const string SecureWebSocketScheme = "wss";
        const int RequestTimeoutMs = 2000;
        const int PortReleaseDelayMs = 200;
        const string LogTag = "[LedInput:Bridge]";

        readonly Uri _baseUri;
        readonly HttpClient _http;

        [Serializable]
        sealed class StateDto { public string udpError = ""; }

        /// <summary>Creates an API client for the bridge whose WebSocket is <paramref name="webSocketUrl"/>.</summary>
        public FloorBridgeApi(string webSocketUrl)
        {
            var ws = new Uri(webSocketUrl);
            string scheme = ws.Scheme == SecureWebSocketScheme ? Uri.UriSchemeHttps
                          : ws.Scheme == WebSocketScheme ? Uri.UriSchemeHttp : ws.Scheme;
            _baseUri = new UriBuilder(scheme, ws.Host, ws.Port).Uri;
            _http = new HttpClient { Timeout = TimeSpan.FromMilliseconds(RequestTimeoutMs) };
        }

        /// <summary>
        /// Asks the bridge to bind its UDP port again if it reports that it could not.
        /// Never throws; logs what it did.
        /// </summary>
        public async Task RebindUdpIfBlockedAsync()
        {
            try
            {
                await Task.Delay(PortReleaseDelayMs).ConfigureAwait(false); // let the OS free the port
                string stateJson = await _http.GetStringAsync(new Uri(_baseUri, StatePath)).ConfigureAwait(false);
                var state = new StateDto();
                JsonUtility.FromJsonOverwrite(stateJson, state);
                if (string.IsNullOrEmpty(state.udpError)) return;

                Debug.Log($"{LogTag} the bridge could not bind its UDP port ({state.udpError}); asking it to bind again.");
                using (var body = new StringContent(UnchangedConfigJson, Encoding.UTF8, JsonContentType))
                using (HttpResponseMessage response = await _http.PostAsync(new Uri(_baseUri, ConfigPath), body).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                        Debug.LogWarning($"{LogTag} the bridge refused the rebind ({(int)response.StatusCode}): " +
                                         "restart the Floor Bridge so it can take the floor's UDP port.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"{LogTag} could not check the bridge's UDP port ({ex.GetBaseException().Message}). " +
                                 "If its page shows a UDP error, restart the Floor Bridge.");
            }
        }

        /// <inheritdoc />
        public void Dispose() => _http.Dispose();
    }
}
