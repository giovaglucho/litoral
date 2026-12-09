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
    /// "correr", "saltar", "agachar"; saltar y agachar se aprietan una vez al empezar el paso). Se repite sin fin.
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
        }

        public static readonly IReadOnlyDictionary<string, string> BuiltIn = new Dictionary<string, string>
        {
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
