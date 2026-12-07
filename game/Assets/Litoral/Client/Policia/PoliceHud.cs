using Litoral.Client.Barrio;
using Litoral.Client.Inventory;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// H2.6: lo que se ve de la policía. Sobre cada policía cercano, un "?" amarillo mientras te está notando y un
    /// "!" rojo mientras te persigue; arriba al centro, "TE PERSIGUE LA POLICÍA" o "TE ESTÁN BUSCANDO".
    /// </summary>
    public sealed class PoliceHud : MonoBehaviour
    {
        private const float MarkerRange = 60f;

        [SerializeField] private PoliceController police;
        [SerializeField] private NeighborhoodHud hud;

        private Camera view;
        private GUIStyle marker;
        private GUIStyle bar;
        private Texture2D chaseColor;
        private Texture2D searchColor;

        private void OnGUI()
        {
            if (police.Force == null || police.Cuffed || (hud != null && hud.Hidden)) return;
            EnsureStyles();
            if (view == null) view = Camera.main;
            PoliceForce force = police.Force;

            if (view != null)
            {
                for (int i = 0; i < force.Officers.Length; i++)
                {
                    PoliceOfficer officer = force.Officers[i];
                    if (!officer.OnDuty) continue;
                    bool chasing = officer.Mode == OfficerMode.Chase;
                    bool noticing = !chasing && officer.NoticeProgress > 0f;
                    if (!chasing && !noticing) continue;
                    Vector3 head = police.Officers[i].transform.position + Vector3.up * 2.25f;
                    if ((head - view.transform.position).magnitude > MarkerRange) continue;
                    Vector3 screen = view.WorldToScreenPoint(head);
                    if (screen.z <= 0f) continue;
                    marker.normal.textColor = chasing ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.85f, 0.25f);
                    GUI.Label(new Rect(screen.x - 20f, Screen.height - screen.y - 30f, 40f, 40f), chasing ? "!" : "?", marker);
                }
            }

            if (ModalUi.Open) return;
            bool chase = force.AnyChasing;
            if (!chase && !force.Hunting) return;
            var area = new Rect(Screen.width / 2f - 170f, 16f, 340f, 34f);
            GUI.DrawTexture(area, chase ? chaseColor : searchColor);
            GUI.Label(area, chase ? "¡TE PERSIGUE LA POLICÍA!" : "TE ESTÁN BUSCANDO", bar);
        }

        private void EnsureStyles()
        {
            if (marker != null) return;
            marker = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bar = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            bar.normal.textColor = Color.white;
            chaseColor = Solid(new Color(0.75f, 0.08f, 0.06f, 0.9f));
            searchColor = Solid(new Color(0.75f, 0.42f, 0.05f, 0.9f));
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
