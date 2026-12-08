using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Simulation.Trash;
using UnityEngine;

namespace Litoral.Client.Trash
{
    /// <summary>El menú junto al contenedor más cercano: "E Revisar", y si está vacío, cuándo se vuelve a llenar.</summary>
    public sealed class TrashHud : MonoBehaviour
    {
        [SerializeField] private TrashController trash;

        private Camera view;

        public bool Hidden { get; set; }

        private void OnGUI()
        {
            if (Hidden || trash.State == null || ModalUi.Open || trash.State.Near < 0 || trash.State.Open >= 0) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            HudKit.Begin();
            TrashBin bin = trash.State.Bins[trash.State.Near];
            Vector3 world = new Vector3(bin.Position.X, bin.Position.Y + 1.6f, bin.Position.Z);
            Vector3 screen = view.WorldToScreenPoint(world);
            if (screen.z <= 0f) return;
            Rect rect = ObjectMenu.Open(screen, "Contenedor de basura", 1, false);
            string detail = bin.HasLoot
                ? (bin.Touched ? "le queda algo adentro" : "lleno · cualquiera lo puede revisar")
                : "vacío · se llena en " + TrashController.Clock(trash.SecondsToRefill(bin));
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), TrashController.UseKey.ToString(), true, "Revisar", detail, true);
        }
    }
}
