using System.IO;
using Litoral.Net;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>F2 parte D: la grabación de controles vuelve igual a como se grabó.</summary>
    public sealed class ControlRecordingTests
    {
        [Test]
        public void LaGrabacionVuelveIgual()
        {
            var writer = new StringWriter();
            ControlRecording.WriteHeader(writer, new Vec3(1.5f, 0.05f, -3f), 90f);
            var walk = new PlayerCommand(InputCodec.Quantize(new CharacterInput { MoveForward = 1f, LookYaw = 45f, Sprint = true }))
            {
                MaskHeld = true, HeldOption = 1,
            };
            ControlRecording.WriteCommand(writer, walk);
            var travel = new PlayerCommand(new CharacterInput())
            {
                Teleport = true, TeleportPosition = new Vec3(10f, 0f, 20f), TeleportYaw = 180f, TeleportFirst = true,
            };
            ControlRecording.WriteCommand(writer, travel);
            ControlRecording.WriteRequest(writer, new HeistRequest
            {
                Kind = HeistRequestKind.QuickMove, From = HeistGrid.Container, ItemX = 2, ItemY = 1, To = HeistGrid.Bag,
            });

            string text = writer.ToString();
            Assert.IsTrue(ControlRecording.IsRecording(text));
            ControlRecording read = ControlRecording.Parse(text);
            Assert.IsTrue(read.HasStart);
            Assert.AreEqual(-3f, read.Start.Z, 1e-3f);
            Assert.AreEqual(90f, read.StartYaw, 1e-3f);
            Assert.AreEqual(2, read.Entries.Count);
            PlayerCommand first = read.Entries[0].Command;
            Assert.AreEqual(walk.Input.MoveForward, first.Input.MoveForward);
            Assert.AreEqual(walk.Input.LookYaw, first.Input.LookYaw, 0.01f);
            Assert.IsTrue(first.Input.Sprint && first.MaskHeld);
            Assert.AreEqual(1, first.HeldOption);
            PlayerCommand second = read.Entries[1].Command;
            Assert.IsTrue(second.Teleport && second.TeleportFirst);
            Assert.AreEqual(20f, second.TeleportPosition.Z, 0.01f);
            Assert.AreEqual(0, read.Entries[0].Requests.Count);
            Assert.AreEqual(1, read.Entries[1].Requests.Count, "el pedido va con el control del tick en que se hizo");
            Assert.AreEqual(HeistRequestKind.QuickMove, read.Entries[1].Requests[0].Kind);
            Assert.AreEqual(2, read.Entries[1].Requests[0].ItemX);
        }

        [Test]
        public void LosRenglonesRotosSeSaltean()
        {
            string text = ControlRecording.Header + "\nC no-es-base64!!\nR AAA=\nX algo\n\nS 1 2\n";
            ControlRecording read = ControlRecording.Parse(text);
            Assert.AreEqual(0, read.Entries.Count);
            Assert.AreEqual(0, read.FirstRequests.Count);
            Assert.IsFalse(read.HasStart);
        }

        [Test]
        public void UnGuionNoEsUnaGrabacion()
        {
            Assert.IsFalse(ControlRecording.IsRecording("2 adelante=1\n1 saltar"));
            Assert.IsFalse(ControlRecording.IsRecording(null));
        }
    }
}
