using Litoral.Client.Barrio;
using Litoral.Client.Heists;
using Litoral.Client.Police;
using Litoral.Simulation.Custody;
using UnityEngine;

namespace Litoral.Client.Custody
{
    /// <summary>
    /// H2.7: barras de rendirse y de "te están esposando", el aviso de manos arriba y el parte
    /// (en blanco y negro: qué perdiste y por qué, y dónde reaparecer).
    /// </summary>
    public sealed class CustodyHud : MonoBehaviour
    {
        [SerializeField] private CustodyController custody;
        [SerializeField] private PoliceController police;
        [SerializeField] private NeighborhoodHud hud;

        private GUIStyle panel;
        private GUIStyle title;
        private GUIStyle heading;
        private GUIStyle body;
        private GUIStyle option;
        private GUIStyle optionOff;
        private GUIStyle small;
        private GUIStyle tag;
        private Texture2D shade;
        private Texture2D barBack;
        private Texture2D barFill;
        private Texture2D cuffFill;
        private Texture2D tagColor;

        private void OnGUI()
        {
            if (custody.State == null || (hud != null && hud.Hidden)) return;
            GUI.depth = -10;
            EnsureStyles();
            RobberCustody state = custody.State;

            if (state.InReport)
            {
                DrawReport(state);
                return;
            }

            if (state.HoldInProgress)
            {
                string label = state.Status == CustodyStatus.Free ? "Levantando las manos…" : "Bajando las manos…";
                Bar(label, state.HoldProgress, barFill, Screen.height * 0.68f);
            }
            if (state.Status == CustodyStatus.Surrendered)
            {
                var area = new Rect(Screen.width / 2f - 210f, 58f, 420f, 30f);
                GUI.DrawTexture(area, tagColor);
                GUI.Label(area, "MANOS ARRIBA · mantené X para bajarlas", tag);
            }
            if (police != null && police.Force != null && police.Force.ArrestProgress > 0f && police.Tuning != null)
            {
                float progress = Mathf.Clamp01(police.Force.ArrestProgress / Mathf.Max(police.Tuning.ArrestSeconds, 0.01f));
                Bar("TE ESTÁN ESPOSANDO", progress, cuffFill, Screen.height * 0.58f);
            }
        }

        private void DrawReport(RobberCustody state)
        {
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), shade);
            ArrestReport report = state.Report;
            float width = 640f;
            var area = new Rect(Screen.width / 2f - width / 2f, Screen.height / 2f - 210f, width, 420f);
            GUI.Box(area, GUIContent.none, panel);
            GUILayout.BeginArea(new Rect(area.x + 28, area.y + 18, area.width - 56, area.height - 30));
            GUILayout.Label("PARTE", small);
            GUILayout.Label(state.Status == CustodyStatus.Fallen ? "CAÍSTE" : "ESPOSADO", title);
            GUILayout.Space(6);
            GUILayout.Label(Reason(report.Reason), body);
            GUILayout.Space(10);
            GUILayout.Label("Qué perdiste", heading);
            GUILayout.Label(Lost(report), body);
            if (report.FameAfter != report.FameBefore)
                GUILayout.Label($"Fama: de {report.FameBefore} a {report.FameAfter}.", body);
            GUILayout.Label("Ya no sos ladrón: para volver a robar, ponete otra vez el pasamontañas en la Ciudad.", body);
            GUILayout.Space(14);
            GUILayout.Label("Dónde reaparecer", heading);
            if (state.Choice == null)
            {
                bool ready = state.ReportTimer >= custody.Tuning.ReportSeconds;
                GUILayout.Label("1 · Tu base — todavía no tenés", optionOff);
                GUILayout.Label("2 · El Parador (Enter)", ready ? option : optionOff);
                float auto = Mathf.Max(0f, custody.Tuning.AutoChooseSeconds - state.ReportTimer);
                GUILayout.Label(ready ? $"Si no elegís, vas al Parador en {Mathf.CeilToInt(auto)} s." : "Leé el parte…", small);
            }
            else
            {
                string place = state.Choice == RespawnPlace.Base ? "tu base" : "el Parador";
                GUILayout.Label($"Reaparecés en {place} en {Mathf.CeilToInt(state.RespawnTimer)} s.", option);
            }
            GUILayout.EndArea();
        }

        private static string Reason(ArrestReason reason)
        {
            switch (reason)
            {
                case ArrestReason.Surrendered: return "Te rendiste y la policía te esposó.";
                case ArrestReason.CuffedWhileDowned: return "Estabas en el piso y la policía te esposó.";
                case ArrestReason.Fell: return "Nadie te levantó a tiempo.";
                default: return "La policía te alcanzó mientras escapabas.";
            }
        }

        private static string Lost(ArrestReport report)
        {
            if (report.LostValue <= 0) return "No llevabas nada encima.";
            string items = report.LostItems == 1 ? "1 objeto" : $"{report.LostItems} objetos";
            if (report.LostItems == 0) return $"{ShopHeistController.Money(report.LostCash)} en efectivo (lo secuestró la policía).";
            if (report.LostCash == 0) return $"La mochila con {items} (valían {ShopHeistController.Money(report.LostValue)}).";
            return $"{ShopHeistController.Money(report.LostCash)} en efectivo y la mochila con {items}: {ShopHeistController.Money(report.LostValue)} en total.";
        }

        private void Bar(string label, float progress, Texture2D fill, float y)
        {
            var area = new Rect(Screen.width / 2f - 200f, y, 400f, 62f);
            GUI.Box(area, GUIContent.none, panel);
            GUI.Label(new Rect(area.x + 14, area.y + 6, area.width - 28, 24), label, body);
            var bar = new Rect(area.x + 14, area.y + 36, area.width - 28, 12);
            GUI.DrawTexture(bar, barBack);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(progress), bar.height), fill);
        }

        private void EnsureStyles()
        {
            if (panel != null) return;
            panel = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 8, 8) };
            panel.normal.background = Solid(new Color(0.06f, 0.07f, 0.09f, 0.9f));
            title = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
            title.normal.textColor = Color.white;
            heading = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            heading.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            body = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            body.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
            option = new GUIStyle(body) { fontStyle = FontStyle.Bold };
            option.normal.textColor = Color.white;
            optionOff = new GUIStyle(body);
            optionOff.normal.textColor = new Color(0.5f, 0.5f, 0.5f);
            small = new GUIStyle(body) { fontSize = 13 };
            small.normal.textColor = new Color(0.65f, 0.65f, 0.65f);
            tag = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            tag.normal.textColor = Color.white;
            shade = Solid(new Color(0f, 0f, 0f, 0.35f));
            barBack = Solid(new Color(1f, 1f, 1f, 0.15f));
            barFill = Solid(new Color(0.95f, 0.95f, 0.95f, 0.95f));
            cuffFill = Solid(new Color(0.9f, 0.2f, 0.15f, 0.95f));
            tagColor = Solid(new Color(0.15f, 0.3f, 0.6f, 0.9f));
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
