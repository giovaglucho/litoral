using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Litoral.Simulation.Characters;
using Litoral.Simulation.Mathematics;

namespace Litoral.Client.Red
{
    /// <summary>
    /// Títere (F1, ADR 0002): un cliente que repite un guion de controles, sin decidir nada. El guion es texto, un paso por
    /// renglón: segundos y qué se aprieta ("adelante=1", "derecha=-0.5", "giro=60" en grados por segundo, "caminar",
    /// "correr", "saltar", "agachar", "pasamontanas"; saltar y agachar se aprietan una vez al empezar el paso; la P del
    /// pasamontañas se mantiene todo el paso). Se repite sin fin.
    /// F3 parte F, para coreografiar sin decidir nada: "hasta=X" termina el paso antes si pasa X (lo mira la ventana:
    /// "alarma", "vereda", "cerca:N", "rendido", "detenido", "coima", "preso"); "hacia=kiosco:a,b" camina o corre hasta ese punto
    /// (termina al llegar) y "perseguir" va hacia el ladrón más cerca.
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
            public bool Surrender;
            public bool Arrest;
            public bool Order;
            public string Bribe;
            public string Crew;
            public string Until;
            public string Toward;
            public bool Chase;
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

            // F3 parte C (con -BotinPrueba y -MochilaPrueba 6x4), en la calle frente a la comisaría. Tiempos del agente; cada
            // ventana entra 0,7 s después de la anterior (agente, lalo, beto, caro) y su guion ya lo descuenta.
            // 1) El agente grita "¡rendite!", Lalo se rinde y lo esposa; Caro llega y le corta el arresto.
            // 2) Beto no se rinde: el agente lo quiere reducir y se le escapa; lo alcanza y lo reduce: cae preso sin equipo.
            // 3) Lalo vuelve, se rinde otra vez y cae preso conservando el equipo. El agente cobra en la mesa de entradas.
            // F3 parte D (con -Titere sosa,tano,alarma,vera): la coima, el refuerzo y la barrera. La coima: Sosa se anota y grita; Tano se rinde, lo esposa y ofrece $ 20.000 (rechazada) y después
            // $ 50.000 (aceptada): queda libre con todo. Después Sosa baja la barrera del Paso y Tano, que quiere salir
            // corriendo de la Ciudad, choca con ella; cuando sube, cruza.
            ["sosa"] = @"
3
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
2
0.1 ir=56,277,270
7.2
0.1 rendite
1.5
3.5 adelante=1 caminar
3 arresto
4
0.1 coima=rechazar
3
0.1 coima=aceptar
6
0.1 ir=barrera
1.5
0.1 mesa=barrera
120",
            ["tano"] = @"
1.3
0.1 ir=50,277,90
1.5
3.5 pasamontanas
9.9
2 rendirse
6
0.1 coima=20000
4
0.1 coima=50000
9
0.1 ir=paso:9
1.5
6 adelante=1 correr
21
5 adelante=1 correr
90",
            // F3 parte D: una vecina en el Puente; con un solo policía de turno y la alarma del kiosco, la Ciudad pide
            // refuerzos y ella responde ahí mismo. Desde atrás se ve a Tano chocar con la barrera.
            ["vera"] = @"
1
0.1 ir=paso:16
33
0.1 mesa=refuerzo
120",
            // F3 parte E (con -Titere nico,ruth,golpe,lupe -GrupoGolpe 3 -VisitaPrueba N): Nico y Ruth se paran al lado del
            // títere del golpe en la vereda del kiosco; Nico invita a Ruth (acepta) y al del golpe (acepta solo): grupo de 3.
            // Se ponen el pasamontañas: la fama arranca en 1. Lupe, sola un poco más allá, arranca en 4. El del golpe sube
            // de fama robando (los demás se alejan: el kiosco atiende a un ladrón a la vez, el más cerca de la puerta); al final
            // el rastrillaje los agarra a todos adentro.
            ["nico"] = @"
1.2
0.1 ir=kiosco:1.5,0
3
0.1 grupo=invitar:ruth
8
0.1 grupo=invitar:golpe
3.5
3.5 pasamontanas
1 giro=180
7 adelante=1 caminar
1 giro=180
600",
            ["ruth"] = @"
0.6
0.1 ir=kiosco:1.5,-1.5
5
0.1 grupo=aceptar
10.2
3.5 pasamontanas
1 giro=180
7 adelante=1 caminar
1 giro=180
600",
            ["lupe"] = @"
0.2
0.1 ir=kiosco:7,-1
11
3.5 pasamontanas
1 giro=180
5 adelante=1 caminar
1 giro=180
600",
            // F3 parte F (con el títere "fuga", que roba el kiosco con la alarma sonando): Ríos se anota y patrulla la cuadra;
            // cuando la alarma sale en su mapa la mira y corre al kiosco; espera a que el ladrón salga a la vereda, lo
            // persigue, le grita "¡rendite!" y lo esposa; rechaza la coima, lo entrega, termina el turno y cobra. Con
            // "-fuga-escapa" y Ramos en vez de Ríos, el ladrón no se rinde: Ramos lo persigue un rato y lo pierde.
            ["rios"] = @"
3
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
2
0.1 ir=kiosco:-40,1.4
180 hasta=alarma
0.6
0.1 mapa=abrir
4
0.1 mapa=cerrar
0.5
25 hacia=kiosco:-36,1.4 correr
90 hasta=vereda
0.4
30 perseguir correr hasta=cerca:13
0.1 rendite
10 perseguir correr hasta=cerca:1.5
6 arresto hasta=detenido
20 hasta=coima
1.5
0.1 coima=rechazar
25 hasta=preso
2.5
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=terminar
600",
            ["ramos"] = @"
3
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
2
0.1 ir=kiosco:-40,1.4
180 hasta=alarma
0.6
0.1 mapa=abrir
4
0.1 mapa=cerrar
0.5
25 hacia=kiosco:-36,1.4 correr
90 hasta=vereda
0.4
30 perseguir correr hasta=cerca:13
0.1 rendite
9 perseguir correr
1.5 caminar adelante=0.5
600",
            ["agente"] = @"
3
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=anotarse
2
0.1 ir=56,277,270
7.2
0.1 rendite
1.5
3.5 adelante=1 caminar
3 arresto
7.9
4 adelante=1 caminar
2.5 arresto
1.5 adelante=1 caminar
6 arresto
0.5
1 giro=180
5.5
0.1 rendite
1.4
4.5 adelante=1 caminar
3 arresto
10
0.1 ir=comisaria
2 adelante=1 caminar
1.5
0.1 mesa=terminar
90",
            ["lalo"] = @"
1.3
0.1 ir=50,277,90
1.5
3.5 pasamontanas
9.9
2 rendirse
11
1 giro=45
2.7 adelante=1 caminar
14.3
1 giro=180
2.7 adelante=1 caminar
1 giro=-45
1.3
2 rendirse
90",
            ["beto"] = @"
0.6
0.1 ir=44,277,270
1.5
3.5 pasamontanas
30.1
1.5 adelante=1 caminar
90",
            ["caro"] = @"
0.1
0.1 ir=50,271.6,0
1.5
3.5 pasamontanas
15.5
2.6 adelante=1 caminar
4 arresto
1 giro=180
2.6 adelante=1 caminar
90",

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

        /// <summary>F3 parte C: mantiene X (rendirse) todo el paso ("rendirse").</summary>
        public bool SurrenderHeld { get; private set; }

        /// <summary>F3 parte C: mantiene E sobre el jugador de al lado todo el paso ("arresto": esposar, reducir o cortar).</summary>
        public bool ArrestHeld { get; private set; }

        /// <summary>F3 parte C: grita "¡rendite!" al empezar el paso ("rendite"); se consume con <see cref="TakeOrder"/>.</summary>
        public bool PendingOrder { get; private set; }

        public bool TakeOrder()
        {
            bool order = PendingOrder;
            PendingOrder = false;
            return order;
        }

        /// <summary>F3 parte D: la coima al empezar el paso ("coima=N" ofrece, "coima=aceptar" o "coima=rechazar" contesta).</summary>
        public string PendingBribe { get; private set; }

        public string TakeBribe()
        {
            string bribe = PendingBribe;
            PendingBribe = null;
            return bribe;
        }

        /// <summary>F3 parte E: el grupo al empezar el paso ("grupo=invitar:Nombre", "grupo=aceptar", "grupo=rechazar", "grupo=dejar").</summary>
        public string PendingCrew { get; private set; }

        public string TakeCrew()
        {
            string crew = PendingCrew;
            PendingCrew = null;
            return crew;
        }

        /// <summary>F3 parte F: si ya pasó lo que espera un "hasta=X" (lo contesta la ventana).</summary>
        public Func<string, bool> Condition { get; set; }

        /// <summary>F3 parte F: dónde queda un "hacia=..." o el ladrón a perseguir ("ladron"); null si no hay.</summary>
        public Func<string, Vec3?> Target { get; set; }

        /// <summary>A cuántos metros de un "hacia=..." se da por llegado.</summary>
        public const float ArriveDistance = 0.8f;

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
                        case "rendirse": step.Surrender = true; break;
                        case "arresto": step.Arrest = true; break;
                        case "rendite": step.Order = true; break;
                        case "coima": step.Bribe = pair.Length > 1 ? pair[1] : "aceptar"; break;
                        case "grupo": step.Crew = pair.Length > 1 ? pair[1] : "aceptar"; break;
                        case "hasta": step.Until = pair.Length > 1 ? pair[1] : null; break;
                        case "hacia": step.Toward = pair.Length > 1 ? pair[1] : null; break;
                        case "perseguir": step.Chase = true; break;
                    }
                }
                if (step.Seconds > 0f) steps.Add(step);
            }
            if (steps.Count == 0) steps.Add(new Step { Seconds = 1f });
            return steps;
        }

        private static float DeltaAngle(float from, float to)
        {
            float d = (to - from) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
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
            SurrenderHeld = step.Surrender;
            ArrestHeld = step.Arrest;
            if (elapsed == 0f && step.Order) PendingOrder = true;
            if (elapsed == 0f && step.Bribe != null) PendingBribe = step.Bribe;
            if (elapsed == 0f && step.Crew != null) PendingCrew = step.Crew;
            if (elapsed == 0f && step.Travel != null) PendingTravel = step.Travel;
            if (elapsed == 0f && step.Place != null) PendingPlace = step.Place;
            if (elapsed == 0f && step.Desk != null) PendingDesk = step.Desk;
            if (elapsed == 0f && step.Map != null) PendingMap = step.Map;
            yaw = (yaw + step.TurnRate * TickSeconds + 360f) % 360f;
            bool reached = false;
            string goal = step.Chase ? "ladron" : step.Toward;
            Vec3? target = goal != null && Target != null ? Target(goal) : null;
            if (target.HasValue)
            {
                float dx = target.Value.X - state.Position.X, dz = target.Value.Z - state.Position.Z;
                float distance = (float)Math.Sqrt(dx * dx + dz * dz);
                float heading = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
                float turn = DeltaAngle(yaw, heading);
                float maxTurn = 300f * TickSeconds;
                yaw = (yaw + Math.Clamp(turn, -maxTurn, maxTurn) + 360f) % 360f;
                reached = !step.Chase && distance <= ArriveDistance;
                float delta = DeltaAngle(yaw, heading) * (float)Math.PI / 180f;
                float speed = step.Forward != 0f ? step.Forward : 1f;
                float scale = reached ? 0f : Math.Min(1f, distance / 1.2f);
                input.MoveForward = (float)Math.Cos(delta) * speed * scale;
                input.MoveRight = (float)Math.Sin(delta) * speed * scale;
            }
            input.LookYaw = yaw;
            elapsed += TickSeconds;
            if (step.Until != null && Condition != null && Condition(step.Until)) reached = true;
            if (reached || elapsed >= step.Seconds - 1e-4f)
            {
                index = (index + 1) % steps.Count;
                elapsed = 0f;
            }
            return input;
        }
    }
}
