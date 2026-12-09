using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Litoral.Simulation.Characters;

namespace Litoral.Client.Red
{
    /// <summary>
    /// Títere (F1, ADR 0002): un cliente que repite un guion de controles, sin decidir nada. El guion es texto, un paso por
    /// renglón: segundos y qué se aprieta ("adelante=1", "derecha=-0.5", "giro=60" en grados por segundo, "caminar",
    /// "correr", "saltar", "agachar", "pasamontanas"; saltar y agachar se aprietan una vez al empezar el paso; la P del
    /// pasamontañas se mantiene todo el paso). Se repite sin fin.
    /// Hay guiones de fábrica (<see cref="BuiltIn"/>) y también se puede pasar un archivo.
    /// </summary>
    public sealed class PuppetInput : Characters.ICharacterInputSource
    {
        private struct Step
        {
            public float Seconds;
            public float Forward;
            public float Right;
            public float TurnRate;
            public bool Walk;
            public bool Sprint;
            public bool Jump;
            public bool Crouch;
            public bool Mask;
            public string Travel;
            public string Place;
            public string Desk;
            public string Map;
        }

        public static readonly IReadOnlyDictionary<string, string> BuiltIn = new Dictionary<string, string>
        {
            // F3 parte B (con -cupo-policia 2): dos se anotan, el tercero no tiene cupo; el primero mira la alarma del
            // kiosco en el mapa, vuelve, termina el turno y cobra; recién ahí el tercero se anota.
            ["poli-a"] = @"
3
0.1 ir=comisaria:-1.5
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
3
2 derecha=-1 caminar
1 giro=180
30
0.1 mapa=abrir
9
0.1 mapa=cerrar
1 giro=180
2 derecha=1 caminar
1
0.1 mesa=terminar
600",
            ["poli-b"] = @"
4.5
0.1 ir=comisaria:1.5
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
3
2 derecha=1 caminar
1 giro=180
600",
            ["poli-c"] = @"
12
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
46
0.1 mesa=anotarse
600",

            // Vuelta completa: camina, trota, dobla, corre, salta, se agacha y se para (360° por vuelta).
            ["recorrido"] = @"
1.5
2 adelante=1 caminar
2 adelante=1
2 adelante=1 giro=60
2 adelante=1 correr
0.8 adelante=1 correr saltar
1 adelante=1 giro=60
2 adelante=0.8 agachar
1 agachar
1.5 adelante=1 giro=60
1 saltar
1.5 giro=60",
            // Ida y vuelta corta, trotando y caminando de costado.
            ["vaiven"] = @"
1
2.5 adelante=1
1 giro=180
2.5 adelante=1 caminar
1 derecha=1
1 derecha=-1
1 giro=-180",
            // F2: viaja del Parador a la Ciudad, se pone el pasamontañas antes del Paso, entra como ladrón, sale y vuelve.
            ["ladron"] = @"
3
0.1 viajar=ciudad
3.5
3.5 pasamontanas
8 adelante=1
1.5 giro=120
8 adelante=1
1.5 giro=120
1.5 pasamontanas
0.1 viajar=parador
3.5",
            // F2: viaja a la Ciudad y entra a cara descubierta (vecino); pasea y vuelve.
            ["vecino"] = @"
4
0.1 viajar=ciudad
3.5
9 adelante=1 caminar
2 giro=90
4 adelante=1
2 giro=90
9 adelante=1
0.1 viajar=parador
3.5",
            // F3 parte A (con "choque-b" a su derecha y "quieto" a su izquierda, que mira): caminan juntos, se dan vuelta
            // y se van al encuentro (quedan cara a cara); se aleja y vuelve corriendo contra el otro, que está quieto
            // (se frena); y lo pasa en diagonal (resbala por al lado).
            ["choque-a"] = @"
2
3 adelante=1 caminar
1 giro=90
2.5 adelante=1 caminar
1.5
1 giro=180
2 adelante=1 caminar
1 giro=180
2 adelante=1 correr
1.5
3 adelante=1 derecha=1 caminar
60",
            ["choque-b"] = @"
2
3 adelante=1 caminar
1 giro=-90
2.5 adelante=1 caminar
60",
            // El que filma: camina un poco detrás de los otros dos y se queda mirando.
            ["quieto"] = @"
2.5
1 adelante=1 caminar
1 giro=20
60",
            // En el lugar: salta cada 2 s y se agacha de vez en cuando (para medir la demora).
            ["saltos"] = @"
2 saltar
2 saltar
2 agachar
2 agachar
2 saltar giro=45",
        };

        private const float TickSeconds = 1f / 30f;

        private readonly List<Step> steps;
        private int index;
        private float elapsed;
        private float yaw;

        private PuppetInput(List<Step> steps, string name)
        {
            this.steps = steps;
            Name = name;
        }

        public string Name { get; }

        /// <summary>Hacia dónde mira el títere (la cámara lo sigue).</summary>
        public float Yaw => yaw;

        public void SetYaw(float value) => yaw = value;

        /// <summary>Si en el último tick mantuvo la tecla del pasamontañas.</summary>
        public bool MaskHeld { get; private set; }

        /// <summary>Un viaje del Parador que pidió el guion ("ciudad" o "parador"); se consume con <see cref="TakeTravel"/>.</summary>
        public string PendingTravel { get; private set; }

        public string TakeTravel()
        {
            string travel = PendingTravel;
            PendingTravel = null;
            return travel;
        }

        /// <summary>
        /// F3 parte B: un lugar al que el guion lo lleva de un salto ("ir=comisaria" o "ir=comisaria:-1.2", corrido a lo
        /// largo de la mesa; necesita un servidor con -viajes-libres).
        /// </summary>
        public string PendingPlace { get; private set; }

        public string TakePlace()
        {
            string place = PendingPlace;
            PendingPlace = null;
            return place;
        }

        /// <summary>F3 parte B: un pedido en la mesa de entradas ("mesa=anotarse", "mesa=terminar" o "mesa=cobrar").</summary>
        public string PendingDesk { get; private set; }

        public string TakeDesk()
        {
            string desk = PendingDesk;
            PendingDesk = null;
            return desk;
        }

        /// <summary>F3 parte B: abrir o cerrar el mapa grande ("mapa=abrir", "mapa=cerrar"), para filmar las marcas.</summary>
        public string PendingMap { get; private set; }

        public string TakeMap()
        {
            string map = PendingMap;
            PendingMap = null;
            return map;
        }

        /// <summary>Un guion de fábrica por nombre o un archivo de texto.</summary>
        public static PuppetInput Load(string nameOrPath)
        {
            string text;
            string name = nameOrPath;
            if (BuiltIn.TryGetValue(nameOrPath ?? "", out string builtIn)) text = builtIn;
            else if (!string.IsNullOrEmpty(nameOrPath) && File.Exists(nameOrPath)) text = File.ReadAllText(nameOrPath);
            else
            {
                name = "recorrido";
                text = BuiltIn[name];
            }
            return new PuppetInput(Parse(text), name);
        }

        private static List<Step> Parse(string text)
        {
            var steps = new List<Step>();
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                string[] words = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                var step = new Step { Seconds = Number(words[0]) };
                for (int i = 1; i < words.Length; i++)
                {
                    string[] pair = words[i].Split('=');
                    switch (pair[0])
                    {
                        case "adelante": step.Forward = Number(pair[1]); break;
                        case "derecha": step.Right = Number(pair[1]); break;
                        case "giro": step.TurnRate = Number(pair[1]); break;
                        case "caminar": step.Walk = true; break;
                        case "correr": step.Sprint = true; break;
                        case "saltar": step.Jump = true; break;
                        case "agachar": step.Crouch = true; break;
                        case "pasamontanas": step.Mask = true; break;
                        case "viajar": step.Travel = pair.Length > 1 ? pair[1] : "ciudad"; break;
                        case "ir": step.Place = pair.Length > 1 ? pair[1] : "comisaria"; break;
                        case "mesa": step.Desk = pair.Length > 1 ? pair[1] : "anotarse"; break;
                        case "mapa": step.Map = pair.Length > 1 ? pair[1] : "abrir"; break;
                    }
                }
                if (step.Seconds > 0f) steps.Add(step);
            }
            if (steps.Count == 0) steps.Add(new Step { Seconds = 1f });
            return steps;
        }

        private static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

        public CharacterInput NextTick(CharacterState state, float lookYaw, float lookPitch)
        {
            Step step = steps[index];
            var input = new CharacterInput
            {
                MoveForward = step.Forward,
                MoveRight = step.Right,
                LookYaw = yaw,
                Walk = step.Walk,
                Sprint = step.Sprint,
                JumpPressed = elapsed == 0f && step.Jump,
                CrouchPressed = elapsed == 0f && step.Crouch,
            };
            MaskHeld = step.Mask;
            if (elapsed == 0f && step.Travel != null) PendingTravel = step.Travel;
            if (elapsed == 0f && step.Place != null) PendingPlace = step.Place;
            if (elapsed == 0f && step.Desk != null) PendingDesk = step.Desk;
            if (elapsed == 0f && step.Map != null) PendingMap = step.Map;
            yaw = (yaw + step.TurnRate * TickSeconds + 360f) % 360f;
            elapsed += TickSeconds;
            if (elapsed >= step.Seconds - 1e-4f)
            {
                index = (index + 1) % steps.Count;
                elapsed = 0f;
            }
            return input;
        }
    }
}
