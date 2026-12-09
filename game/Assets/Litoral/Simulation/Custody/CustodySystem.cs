using System;
using Litoral.Simulation.Robbery;

namespace Litoral.Simulation.Custody
{
    /// <summary>
    /// Rendición, derribo, esposado y reaparición (GDD §6 y §7). Siempre hay una salida "menos mala":
    /// caer &lt; rendirse &lt; coima.
    /// - Libre: manteniendo la tecla, quieto, levanta las manos (rendido). Rendido: manteniéndola otra vez las baja.
    /// - Si la vida llega a cero queda en el piso con un contador: lo levantan, se rinde desde ahí o cae.
    /// - Esposado o caído: ve el parte y elige dónde reaparecer (la base, si tiene, o el Parador); luego una cuenta regresiva.
    /// Lo que se pierde (la mochila) lo decide quien llama a <see cref="Cuff"/> o <see cref="Fall"/>, que arma el parte.
    /// </summary>
    public static class CustodySystem
    {
        public static void Tick(RobberCustody custody, CustodyTuning tuning, bool holdingKey, float speed, float deltaTime)
        {
            if (custody == null) throw new ArgumentNullException(nameof(custody));
            custody.Events.Clear();
            switch (custody.Status)
            {
                case CustodyStatus.Free:
                    if (HoldDone(custody, tuning.SurrenderSeconds, holdingKey, speed <= tuning.CancelSpeed, deltaTime))
                    {
                        custody.Status = CustodyStatus.Surrendered;
                        custody.Events.Add(CustodyEvent.Surrendered);
                    }
                    break;
                case CustodyStatus.Surrendered:
                    if (custody.SurrenderedOnFloor) break;
                    if (HoldDone(custody, tuning.HandsDownSeconds, holdingKey, true, deltaTime))
                    {
                        custody.Status = CustodyStatus.Free;
                        custody.Events.Add(CustodyEvent.HandsDown);
                    }
                    break;
                case CustodyStatus.Downed:
                    if (HoldDone(custody, tuning.SurrenderFromDownSeconds, holdingKey, true, deltaTime))
                    {
                        custody.Status = CustodyStatus.Surrendered;
                        custody.SurrenderedOnFloor = true;
                        custody.Events.Add(CustodyEvent.Surrendered);
                        break;
                    }
                    custody.DownedTimer = Math.Max(0f, custody.DownedTimer - deltaTime);
                    if (custody.DownedTimer <= 0f) custody.Events.Add(CustodyEvent.Fell); // quien escucha llama a Fall con el parte
                    break;
                case CustodyStatus.Detained:
                    if (custody.HandoverTimer <= 0f) break;
                    custody.HandoverTimer = Math.Max(0f, custody.HandoverTimer - deltaTime);
                    if (custody.HandoverTimer <= 0f) custody.Events.Add(CustodyEvent.HandoverDue); // quien escucha llama a Cuff con el parte
                    break;
                case CustodyStatus.Cuffed:
                case CustodyStatus.Fallen:
                    UpdateReport(custody, tuning, deltaTime);
                    break;
            }
        }

        /// <summary>
        /// F3 parte C: un policía lo esposó (rendido, en el piso o reducido sin rendirse). Queda quieto esperando que lo
        /// entreguen durante <paramref name="handoverSeconds"/>; mientras, otro ladrón le puede cortar el arresto. Se anota
        /// cómo cayó y si conserva el equipo (solo rendido). Devuelve false si ya estaba esposado o viendo el parte.
        /// </summary>
        public static bool Detain(RobberCustody custody, float handoverSeconds)
        {
            if (custody.Status == CustodyStatus.Detained || custody.InReport) return false;
            custody.DetainKeepsEquipment = custody.Status == CustodyStatus.Surrendered;
            custody.DetainReason = custody.Status == CustodyStatus.Downed || custody.SurrenderedOnFloor
                ? ArrestReason.CuffedWhileDowned
                : custody.Status == CustodyStatus.Surrendered ? ArrestReason.Surrendered : ArrestReason.Caught;
            custody.Status = CustodyStatus.Detained;
            custody.HandoverTimer = Math.Max(0.01f, handoverSeconds);
            custody.Hold = null;
            custody.Events.Add(CustodyEvent.Detained);
            return true;
        }

        /// <summary>F3 parte C: otro ladrón le cortó el arresto: vuelve a moverse (con las manos abajo).</summary>
        public static bool Release(RobberCustody custody)
        {
            if (custody.Status != CustodyStatus.Detained) return false;
            custody.Status = CustodyStatus.Free;
            custody.SurrenderedOnFloor = false;
            custody.HandoverTimer = 0f;
            custody.Hold = null;
            custody.Events.Add(CustodyEvent.Released);
            return true;
        }

        /// <summary>
        /// En red, la ventana copia lo que decide el servidor (libre, rendido o esposado; el parte llega aparte, con
        /// <see cref="Cuff"/>). Avisa con los mismos eventos. No toca un parte en curso.
        /// </summary>
        public static void Mirror(RobberCustody custody, CustodyStatus status, float handoverTimer = 0f)
        {
            if (custody.InReport || status == CustodyStatus.Cuffed || status == CustodyStatus.Fallen) return;
            if (status == CustodyStatus.Detained) custody.HandoverTimer = handoverTimer;
            if (custody.Status == status) return;
            CustodyStatus before = custody.Status;
            custody.Status = status;
            custody.Hold = null;
            if (status == CustodyStatus.Surrendered) custody.Events.Add(CustodyEvent.Surrendered);
            else if (status == CustodyStatus.Detained) custody.Events.Add(CustodyEvent.Detained);
            else if (status == CustodyStatus.Free)
            {
                custody.SurrenderedOnFloor = false;
                custody.Events.Add(before == CustodyStatus.Detained ? CustodyEvent.Released : CustodyEvent.HandsDown);
            }
        }

        /// <summary>Reapareció (el servidor lo libera cuando la ventana lo lleva al lugar elegido).</summary>
        public static void Respawn(RobberCustody custody, CustodyTuning tuning)
        {
            if (!custody.InReport) return;
            custody.Status = CustodyStatus.Free;
            custody.Health = tuning.MaxHealth;
            custody.SurrenderedOnFloor = false;
            custody.Hold = null;
            custody.Choice = null;
            custody.Events.Add(CustodyEvent.Respawned);
        }

        /// <summary>Daño (llega con las armas, H5). Un rendido no recibe daño; con vida cero queda en el piso.</summary>
        public static void Damage(RobberCustody custody, CustodyTuning tuning, float amount)
        {
            if (custody.Status != CustodyStatus.Free || amount <= 0f) return;
            custody.Health = Math.Max(0f, custody.Health - amount);
            if (custody.Health > 0f) return;
            custody.Status = CustodyStatus.Downed;
            custody.DownedTimer = tuning.DownedSeconds;
            custody.Hold = null;
            custody.Events.Add(CustodyEvent.Downed);
        }

        /// <summary>Un compañero lo levanta del piso.</summary>
        public static void Revive(RobberCustody custody, CustodyTuning tuning)
        {
            if (custody.Status != CustodyStatus.Downed) return;
            custody.Status = CustodyStatus.Free;
            custody.Health = tuning.ReviveHealth;
            custody.Hold = null;
            custody.Events.Add(CustodyEvent.Revived);
        }

        /// <summary>
        /// Si conserva el equipo al caer preso (GDD §6): solo con las manos arriba, de pie o rendido desde el piso. Atrapado
        /// corriendo, esposado en el piso sin rendirse o caído, pierde todo, equipo incluido. Se pregunta antes de <see cref="Cuff"/>.
        /// </summary>
        public static bool KeepsEquipment(RobberCustody custody) =>
            custody.Status == CustodyStatus.Detained ? custody.DetainKeepsEquipment : custody.Status == CustodyStatus.Surrendered;

        /// <summary>Lo esposaron. Devuelve el motivo para el parte (según cómo estaba).</summary>
        public static ArrestReason Cuff(RobberCustody custody, ArrestReport report)
        {
            ArrestReason reason = custody.Status == CustodyStatus.Detained ? custody.DetainReason
                : custody.Status == CustodyStatus.Downed || custody.SurrenderedOnFloor
                ? ArrestReason.CuffedWhileDowned
                : custody.Status == CustodyStatus.Surrendered ? ArrestReason.Surrendered : ArrestReason.Caught;
            report.Reason = reason;
            StartReport(custody, CustodyStatus.Cuffed, report);
            custody.Events.Add(CustodyEvent.Cuffed);
            return reason;
        }

        /// <summary>En red: el servidor ya decidió que cayó preso y manda el parte armado (con el motivo). Lo muestra tal cual.</summary>
        public static void ShowReport(RobberCustody custody, ArrestReport report)
        {
            if (custody.InReport) return;
            StartReport(custody, CustodyStatus.Cuffed, report);
            custody.Events.Add(CustodyEvent.Cuffed);
        }

        /// <summary>Cayó (se le terminó el contador en el piso).</summary>
        public static void Fall(RobberCustody custody, ArrestReport report)
        {
            report.Reason = ArrestReason.Fell;
            StartReport(custody, CustodyStatus.Fallen, report);
        }

        /// <summary>Elige dónde reaparecer. La base solo si tiene una; antes de tiempo no se puede.</summary>
        public static bool Choose(RobberCustody custody, CustodyTuning tuning, RespawnPlace place)
        {
            if (!custody.CanChoose || custody.ReportTimer < tuning.ReportSeconds) return false;
            if (place == RespawnPlace.Base && !custody.HasBase) return false;
            custody.Choice = place;
            custody.RespawnTimer = tuning.RespawnSeconds;
            return true;
        }

        private static void UpdateReport(RobberCustody custody, CustodyTuning tuning, float deltaTime)
        {
            custody.ReportTimer += deltaTime;
            if (custody.Choice == null)
            {
                if (custody.ReportTimer >= tuning.AutoChooseSeconds) Choose(custody, tuning, RespawnPlace.Parador);
                return;
            }
            custody.RespawnTimer = Math.Max(0f, custody.RespawnTimer - deltaTime);
            if (custody.RespawnTimer > 0f) return;
            custody.Status = CustodyStatus.Free;
            custody.Health = tuning.MaxHealth;
            custody.SurrenderedOnFloor = false;
            custody.Hold = null;
            custody.Events.Add(CustodyEvent.Respawned);
        }

        private static void StartReport(RobberCustody custody, CustodyStatus status, ArrestReport report)
        {
            custody.Status = status;
            custody.Report = report;
            custody.ReportTimer = 0f;
            custody.Choice = null;
            custody.RespawnTimer = 0f;
            custody.Hold = null;
        }

        /// <summary>Acción de mantener: para volver a empezar hay que soltar la tecla.</summary>
        private static bool HoldDone(RobberCustody custody, float seconds, bool holding, bool allowed, float deltaTime)
        {
            if (!holding)
            {
                custody.Hold = null;
                return false;
            }
            if (custody.Hold == null) custody.Hold = new HoldAction(seconds);
            if (custody.Hold.Done) return false; // terminó y sigue apretada: esperar a que suelte
            HoldResult result = custody.Hold.Tick(true, allowed, deltaTime);
            if (result == HoldResult.Cancelled) custody.Hold = null;
            return result == HoldResult.Completed;
        }
    }
}
