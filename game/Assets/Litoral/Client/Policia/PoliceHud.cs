using Litoral.Client.Barrio;
using Litoral.Client.Interface;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// H2.6: sobre cada policía cercano, un "?" amarillo mientras te está notando y un "!" rojo mientras te persigue.
    /// Los avisos de persecución y búsqueda los dibuja <see cref="GameHud"/> (H2.8).
    /// </summary>
    public sealed class PoliceHud : MonoBehaviour
    {
        private const float MarkerRange = 60f;
        private static readonly Color Noticing = new Color32(242, 200, 74, 255);

        [SerializeField] private PoliceController police;
        [SerializeField] private NeighborhoodHud hud;

        private Camera view;

        private void OnGUI()
        {
            if (police.Force == null || police.Cuffed || (hud != null && hud.Hidden)) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            HudKit.Begin();
            float s = HudKit.Scale;
            PoliceForce force = police.Force;
            GUIStyle style = HudKit.Text(20, true, false, TextAnchor.MiddleCenter);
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
                var rect = new Rect(screen.x / s - 15f, (Screen.height - screen.y) / s - 32f, 30f, 30f);
                HudKit.Panel(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), Color.white, 17);
                HudKit.Panel(rect, chasing ? HudKit.Red : Noticing, 15);
                HudKit.Label(rect, chasing ? "!" : "?", style, chasing ? HudKit.Cream : HudKit.Dark);
            }
        }
    }
}
