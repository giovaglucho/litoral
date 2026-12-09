using System;
using System.Collections.Generic;
using Litoral.Simulation.Mathematics;
using Litoral.Simulation.Police;
using Litoral.Simulation.Roles;

namespace Litoral.Net
{
    /// <summary>
    /// F3 parte B: la comisaría en el servidor. Atiende la mesa de entradas (anotarse con cupo, terminar el turno y
    /// cobrar) y lleva la radio de la policía: cuando un golpe queda denunciado, una marca en la zona y una línea en el
    /// registro. Todo se decide acá; los clientes piden y ven.
    /// </summary>
    public sealed class ServerPolice
    {
        private readonly Random random;

        public ServerPolice(PoliceTuning tuning, Vec3 desk, int seed = 1)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Desk = desk;
            random = new Random(seed);
        }

        public PoliceTuning Tuning { get; }

        /// <summary>Dónde se para el que se anota, frente a la mesa de entradas.</summary>
        public Vec3 Desk { get; }

        public PoliceRadio Radio { get; } = new PoliceRadio();

        /// <summary>Radio del círculo de una marca de alarma (m).</summary>
        public float AlarmRadius { get; set; } = 45f;

        public bool AtDesk(ServerPlayer p) => (p.State.Position - Desk).HorizontalLength <= Tuning.DeskDistance;

        public static int OnDuty(IEnumerable<ServerPlayer> players)
        {
            int count = 0;
            foreach (ServerPlayer p in players) if (p.Duty.OnDuty) count++;
            return count;
        }

        /// <summary>Un pedido de la mesa. Guarda la respuesta en el jugador (viaja en el próximo mensaje de la policía).</summary>
        public PoliceRefusal Request(ServerPlayer p, PoliceRequestKind kind, IEnumerable<ServerPlayer> players)
        {
            p.PoliceRequestsSeen++;
            p.LastPoliceRequest = kind;
            p.LastPolicePaid = 0;
            PoliceRefusal refusal;
            int paid = 0;
            switch (kind)
            {
                case PoliceRequestKind.SignUp:
                    refusal = p.Role == null ? PoliceRefusal.NotNeighbor
                        : PoliceDeskSystem.SignUp(p.Role, p.Duty, ref p.Bag, OnDuty(players), AtDesk(p), Tuning);
                    break;
                case PoliceRequestKind.EndShift:
                    refusal = PoliceDeskSystem.EndShift(p.Role, p.Duty, ref p.Bag, AtDesk(p), Tuning, out paid);
                    break;
                case PoliceRequestKind.Collect:
                    refusal = PoliceDeskSystem.Collect(p.Duty, p.Bag, AtDesk(p), out paid);
                    break;
                default:
                    refusal = PoliceRefusal.TooFar;
                    break;
            }
            p.LastPoliceRefusal = refusal;
            p.LastPolicePaid = paid;
            return refusal;
        }

        /// <summary>Se fue de la Ciudad o de la partida de turno: el turno termina y lo ganado queda pendiente.</summary>
        public void Abandon(ServerPlayer p) => PoliceDeskSystem.Abandon(p.Duty, ref p.Bag, Tuning);

        /// <summary>Un golpe quedó denunciado: marca en la zona y línea en el registro.</summary>
        public AlarmMark Alarm(Vec3 place, string placeName, double time) =>
            Radio.Alarm(place, placeName, AlarmRadius, time, (float)random.NextDouble(), 0.3f + 0.7f * (float)random.NextDouble());

        public void Tick(double now) => Radio.Expire(now, Tuning.AlarmMarkMinutes);
    }
}
