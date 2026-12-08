using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// El plano del Parador para el minimapa y el mapa grande: rectángulos en metros desde la esquina sudoeste del predio
    /// (X este, Z norte). Son los mismos números que tools/blender/parador_modelo.py.
    /// </summary>
    public static class ParadorPlan
    {
        public readonly struct Area
        {
            public readonly Rect Box;
            public readonly Color Color;
            public readonly string Name;

            public Area(float x0, float z0, float x1, float z1, Color color, string name = null)
            {
                Box = Rect.MinMaxRect(x0, z0, x1, z1);
                Color = color;
                Name = name;
            }
        }

        public static readonly Color Grass = new Color32(150, 178, 110, 255);

        public static readonly Area[] Areas =
        {
            new Area(-400f, -14f, 500f, -2f, new Color32(206, 190, 160, 255)),          // banquinas
            new Area(-400f, -12f, 500f, -4f, new Color32(120, 118, 116, 255)),          // la ruta
            new Area(0f, 0f, 100f, 62f, new Color32(214, 204, 186, 255)),                // playa de ripio
            new Area(34f, 26f, 68f, 30f, new Color32(190, 150, 120, 255)),               // galería
            new Area(34f, 30f, 68f, 45f, new Color32(168, 82, 62, 255), "BAR"),          // bar y timba
            new Area(71f, 10f, 74f, 42f, new Color32(190, 150, 120, 255)),               // galería de las piezas
            new Area(74f, 10f, 82f, 42f, new Color32(140, 110, 90, 255), "PIEZAS"),
            new Area(36f, 12f, 44f, 18f, new Color32(200, 70, 60, 255)),                 // surtidor
            new Area(90f, 45.6f, 97f, 52.4f, new Color32(150, 160, 170, 255)),           // tanque
        };
    }
}
