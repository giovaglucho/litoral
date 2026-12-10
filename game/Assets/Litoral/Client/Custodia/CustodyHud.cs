using Litoral.Client.Barrio;
using Litoral.Client.Heists;
using Litoral.Simulation.Custody;
using Litoral.Client.Interface;
using UnityEngine;

namespace Litoral.Client.Custody
{
    /// <summary>
    /// H2.7: el parte (la pantalla en blanco y negro: qué perdiste y por qué, y dónde reaparecer), con el estilo
    /// de la pantalla de juego (H2.8). Las barras de rendirse y de "te están esposando" las dibuja <see cref="GameHud"/>.
    /// </summary>
    public sealed class CustodyHud : MonoBehaviour
    {
        private const float Width = 640f;

        [SerializeField] private CustodyController custody;
        [SerializeField] private NeighborhoodHud hud;

        private void OnGUI()
        {
            if (custody.State == null || !custody.State.InReport || (hud != null && hud.Hidden)) return;
            GUI.depth = -10;
            HudKit.Begin();
            RobberCustody state = custody.State;
            ArrestReport report = state.Report;
            HudKit.Fill(new Rect(0f, 0f, HudKit.W, HudKit.H), new Color(0f, 0f, 0f, 0.35f));

            GUIStyle tag = HudKit.Text(13, true, true);
            GUIStyle title = HudKit.Text(44, true, false);
            GUIStyle heading = HudKit.Text(13, true, true);
            GUIStyle body = HudKit.Text(16, false, false, TextAnchor.UpperLeft, true);
            GUIStyle strong = HudKit.Text(16, true, false, TextAnchor.UpperLeft, true);
            GUIStyle small = HudKit.Text(13, false, false, TextAnchor.UpperLeft, true);
            float inner = Width - 64f;

            string lost = Lost(report);
            string equipment = Equipment(report);
            string fame = report.FameAfter != report.FameBefore ? $"Fama: de {report.FameBefore} a {report.FameAfter}." : null;
            const string role = "Ya no sos ladrón: para volver a robar, ponete otra vez el pasamontañas en la Ciudad.";
            float lostHeight = HudKit.Height(lost, body, inner) + (equipment != null ? HudKit.Height(equipment, body, inner) : 0f) + (fame != null ? HudKit.Height(fame, body, inner) : 0f)
                + HudKit.Height(role, body, inner);
            float height = 28f + 18f + 54f + 40f + 22f + lostHeight + 6f + 20f + 24f + (state.Choice == null ? 84f : 26f) + 28f;
            var rect = new Rect((HudKit.W - Width) / 2f, (HudKit.H - height) / 2f, Width, height);
            HudKit.Panel(rect, HudKit.InkSolid, 14);
            float x = rect.x + 32f;
            float y = rect.y + 28f;

            HudKit.Label(new Rect(x, y, inner, 18f), "PARTE", tag, HudKit.CreamDim);
            y += 18f;
            string heading0 = report.Reason == ArrestReason.Sweep ? "RASTRILLAJE" : state.Status == CustodyStatus.Fallen ? "CAÍSTE" : "ESPOSADO";
            HudKit.Label(new Rect(x, y, inner, 52f), heading0, title, HudKit.Cream);
            y += 54f;
            HudKit.Label(new Rect(x, y, inner, 24f), Reason(report), body, HudKit.Cream);
            y += 40f;

            HudKit.Label(new Rect(x, y, inner, 18f), "QUÉ PERDISTE", heading, HudKit.CreamDim);
            y += 22f;
            y = Paragraph(x, y, inner, lost, strong, HudKit.Cream);
            if (equipment != null) y = Paragraph(x, y, inner, equipment, report.KeptEquipment ? body : strong, HudKit.Cream);
            if (fame != null) y = Paragraph(x, y, inner, fame, body, HudKit.Cream);
            y = Paragraph(x, y, inner, role, body, HudKit.CreamDim);
            y += 20f;

            HudKit.Label(new Rect(x, y, inner, 18f), "DÓNDE REAPARECER", heading, HudKit.CreamDim);
            y += 24f;
            if (state.Choice == null)
            {
                bool ready = state.ReportTimer >= custody.Tuning.ReportSeconds;
                Option(x, y, "1", "Tu base", "todavía no tenés", false);
                Option(x, y + 30f, "2", "El Parador", "Enter", ready);
                float auto = Mathf.Max(0f, custody.Tuning.AutoChooseSeconds - state.ReportTimer);
                HudKit.Label(new Rect(x, y + 64f, inner, 18f),
                    ready ? $"Si no elegís, vas al Parador en {Mathf.CeilToInt(auto)} s." : "Leé el parte…", small, HudKit.CreamDim);
            }
            else
            {
                string place = state.Choice == RespawnPlace.Base ? "tu base" : "el Parador";
                HudKit.Label(new Rect(x, y, inner, 24f), $"Reaparecés en {place} en {Mathf.CeilToInt(state.RespawnTimer)} s.", strong, HudKit.Cream);
            }
        }

        private static float Paragraph(float x, float y, float width, string text, GUIStyle style, Color color)
        {
            float height = HudKit.Height(text, style, width);
            HudKit.Label(new Rect(x, y, width, height), text, style, color);
            return y + height + 2f;
        }

        private static void Option(float x, float y, string key, string name, string detail, bool enabled)
        {
            HudKit.Key(new Rect(x, y + 1f, 26f, 24f), key, enabled);
            GUIStyle style = HudKit.Text(16, true, false, TextAnchor.MiddleLeft);
            float width = HudKit.Width(name, style);
            HudKit.Label(new Rect(x + 38f, y, width + 4f, 26f), name, style, enabled ? HudKit.Cream : HudKit.CreamDim);
            HudKit.Label(new Rect(x + 48f + width, y, 300f, 26f), detail, HudKit.Text(13, false, false, TextAnchor.MiddleLeft), HudKit.CreamDim);
        }

        private static string Reason(ArrestReport report)
        {
            // F3 parte C: en red se sabe qué policía fue.
            string who = string.IsNullOrEmpty(report.Officer) ? "la policía" : report.Officer;
            switch (report.Reason)
            {
                case ArrestReason.Surrendered: return $"Te rendiste y te esposó {who}.";
                case ArrestReason.CuffedWhileDowned: return $"Estabas en el piso y te esposó {who}.";
                case ArrestReason.Fell: return "Nadie te levantó a tiempo.";
                case ArrestReason.Sweep: return "Se te terminó la visita: la policía rastrilló la Ciudad y te agarró adentro.";
                default: return string.IsNullOrEmpty(report.Officer) ? "La policía te alcanzó mientras escapabas." : $"No te rendiste: te redujo {who}.";
            }
        }

        /// <summary>Qué pasó con el equipo (hoy, la mochila comprada). Null si llevaba la de arranque.</summary>
        private static string Equipment(ArrestReport report)
        {
            if (report.BagWidth <= 0) return null;
            string bag = $"la mochila de {report.BagWidth} × {report.BagHeight}";
            if (report.Reason == ArrestReason.Sweep) return $"Conservaste tu equipo ({bag}).";
            return report.KeptEquipment
                ? $"Te rendiste: conservaste tu equipo ({bag})."
                : $"No te rendiste: perdiste también tu equipo ({bag}). Volvés con la mochila de arranque.";
        }

        private static string Lost(ArrestReport report)
        {
            if (report.LostValue <= 0) return "No llevabas nada encima.";
            string items = report.LostItems == 1 ? "1 objeto" : $"{report.LostItems} objetos";
            if (report.LostItems == 0) return $"{ShopHeistController.Money(report.LostCash)} en efectivo (lo secuestró la policía).";
            if (report.LostCash == 0) return $"La mochila con {items} (valían {ShopHeistController.Money(report.LostValue)}).";
            return $"{ShopHeistController.Money(report.LostCash)} en efectivo y la mochila con {items}: {ShopHeistController.Money(report.LostValue)} en total.";
        }
    }
}
