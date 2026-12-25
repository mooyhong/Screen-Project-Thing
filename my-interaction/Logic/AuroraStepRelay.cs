using LedVenue;
using System.Net.Sockets;
using System.Text;

namespace Games {
    public sealed class AuroraStepRelay : FloorGame {
        UdpClient sender;
        protected override void OnLayout() {}
        protected override void OnBegin() {
            sender?.Dispose();
            sender = new UdpClient();
        }
        protected override void OnStep(FloorStep step) {
            if (sender == null) return;
            var data = Encoding.ASCII.GetBytes($"{step.Cell.x},{step.Cell.y}");
            try { sender.Send(data, data.Length, "127.0.0.1", 47801); }
            catch (SocketException) { /* A missed UDP event must not halt the venue. */ }
        }
        protected override void OnEnd() {
            sender?.Dispose();
            sender = null;
        }
    }
}
