using System.Collections.Generic;
using Litoral.Client.Barrio;
using Litoral.Client.Characters;
using Litoral.Client.Custody;
using Litoral.Client.Fame;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Inventory;
using Litoral.Client.Police;
using Litoral.Client.Roles;
using Litoral.Simulation.Custody;
using Litoral.Simulation.Fame;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Police;
using Litoral.Simulation.Robbery;
using Litoral.Simulation.Roles;
using UnityEngine;

namespace Litoral.Client.Interface
{
    /// <summary>
    /// H2.8: la pantalla de juego según la maqueta aprobada (GDD §17).
    /// Arriba: minimapa (izquierda), rumbo y avisos grandes (centro), objetivo y datos del golpe (derecha).
    /// Abajo: avisos recientes, vida y ayuda (izquierda); rol, modo, fama y bonificaciones (centro);
    /// lo que llevás encima y las ranuras (derecha). Las acciones largas muestran su barra abajo al centro.
    /// El menú junto al objeto lo dibujan <see cref="HeistHud"/> y <see cref="FenceHud"/>; el parte, <see cref="CustodyHud"/>.
    /// </summary>
    public sealed class GameHud : MonoBehaviour
    {
        private const float BannerSeconds = 4.5f;
        private const float LogSeconds = 45f;
        private const int LogLines = 4;
        private const float HelpOnStartSeconds = 12f;
        private const float MapSize = 220f;
        private const float MapMeters = 180f;
        private const float Margin = 28f;

        [SerializeField] private NeighborhoodHud screen;
        [SerializeField] private PassMonitor monitor;
        [SerializeField] private PlayerRoleController roles;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private ShopHeistController heist;
        [SerializeField] private FenceController fence;
        [SerializeField] private FameController fame;
        [SerializeField] private PoliceController police;
        [SerializeField] private CustodyController custody;
        [SerializeField] private Litoral.Client.Banking.BankController bank;
        [SerializeField] private Litoral.Client.Trash.TrashController trash;
        [Tooltip("Centro de cada calle (los mismos datos que usa la policía)")]
        [SerializeField] private PoliceSettings streets;
        [Header("Mapa: la costa (ver tools/blender/barrio_modelo.py)")]
        [SerializeField] private float avenueWest = 360f;
        [SerializeField] private float parkWest = 384f;
        [SerializeField] private float cliffWest = 424f;
        [SerializeField] private float walkWest = 444f;
        [SerializeField] private float riverWest = 458f;
        [SerializeField] private Vector2 bridgeZ = new Vector2(392f, 410f);
        [SerializeField] private Vector2 walkwayZ = new Vector2(180f, 195f);
        [SerializeField] private float cityNorth = 375f;

        private readonly struct Message
        {
            public readonly string Title;
            public readonly string Text;
            public readonly Color Back;
            public readonly float Time;
            public readonly string Clock;

            public Message(string title, string text, Color back, float time)
            {
                Title = title;
                Text = text;
                Back = back;
                Time = time;
                Clock = System.DateTime.Now.ToString("HH:mm");
            }
        }

        private readonly List<Message> log = new List<Message>();
        private Message current;
        private bool hasCurrent;
        private float lastSeen = -100f;
        private bool showHelp = true;
        private float helpUntil;
        private float firstEta = -1f;
        private Texture2D arrow;
        private Camera view;

        private void Start()
        {
            helpUntil = Time.time + HelpOnStartSeconds;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.H))
            {
                bool open = showHelp && Time.time < helpUntil;
                showHelp = !open;
                helpUntil = showHelp ? float.PositiveInfinity : 0f;
            }
            CollectMessages();
        }

        // ------------------------------------------------------------------ avisos

        /// <summary>Junta el aviso más nuevo de cada sistema (cruzar el Paso, rol, golpe, reducidor, policía, fama, custodia).</summary>
        private void CollectMessages()
        {
            Consider(roles.MessageTitle, roles.MessageText, HudKit.InkSolid, roles.MessageTime);
            if (heist != null) Consider(heist.MessageTitle, heist.MessageText, heist.MessageGood ? HudKit.GoodBack : HudKit.AlarmRed, heist.MessageTime);
            if (fence != null) Consider(fence.MessageTitle, fence.MessageText, fence.MessageGood ? HudKit.GoodBack : HudKit.AlarmRed, fence.MessageTime);
            if (police != null) Consider(police.MessageTitle, police.MessageText, police.MessageGood ? HudKit.GoodBack : HudKit.AlarmRed, police.MessageTime);
            if (fame != null) Consider(fame.MessageTitle, fame.MessageText, HudKit.FameBack, fame.MessageTime);
            if (bank != null) Consider(bank.MessageTitle, bank.MessageText, bank.MessageAsk ? HudKit.InkSolid : bank.MessageGood ? HudKit.GoodBack : HudKit.AlarmRed, bank.MessageTime);
            var map = Litoral.Client.Map.BigMap.Instance;
            if (map != null) Consider(map.MessageTitle, map.MessageText, new Color32(70, 46, 112, 235), map.MessageTime);
            if (trash != null) Consider(trash.MessageTitle, trash.MessageText, HudKit.GoodBack, trash.MessageTime);
            if (custody != null) Consider(custody.MessageTitle, custody.MessageText, custody.MessageGood ? HudKit.GoodBack : HudKit.AlarmRed, custody.MessageTime);
        }

        private void Consider(string title, string text, Color back, float time)
        {
            if (string.IsNullOrEmpty(title) || time <= lastSeen) return;
            lastSeen = time;
            current = new Message(title, text, back, time);
            hasCurrent = true;
            log.Add(current);
            if (log.Count > 12) log.RemoveAt(0);
        }

        // ------------------------------------------------------------------ dibujo

        private void OnGUI()
        {
            if (screen != null && screen.Hidden) return;
            if (custody != null && custody.State != null && custody.State.InReport) return; // el parte ocupa la pantalla
            HudKit.Begin();
            if (view == null) view = Camera.main;

            if (ModalUi.Open)
            {
                // Con una ventana abierta (mochila, mueble, reducidor) solo el aviso, abajo.
                DrawMessage(HudKit.H - 120f, true);
                return;
            }

            DrawMap();
            DrawCompass();
            float y = 84f;
            y = DrawMessage(y, false);
            DrawStatus(y);
            DrawObjective();
            DrawLog();
            DrawHealth();
            DrawHelp();
            DrawRoleAndFame();
            DrawSlots();
            DrawLongAction();
            HudKit.Label(new Rect(HudKit.W - 70f, 6f, 60f, 16f), $"{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):0} FPS",
                HudKit.Text(11, false, true, TextAnchor.UpperRight), HudKit.CreamDim);
        }

        /// <summary>Aviso grande, arriba al centro. Devuelve dónde sigue lo de abajo.</summary>
        private float DrawMessage(float top, bool bottom)
        {
            if (!hasCurrent) return top;
            float since = Time.time - current.Time;
            if (since >= BannerSeconds) return top;
            float alpha = Mathf.Clamp01((BannerSeconds - since) / 0.6f);
            GUIStyle titleStyle = HudKit.Text(26, true, false, TextAnchor.UpperCenter);
            GUIStyle textStyle = HudKit.Text(15, false, false, TextAnchor.UpperCenter, true);
            float width = Mathf.Clamp(Mathf.Max(HudKit.Width(current.Title, titleStyle) + 60f, 480f), 480f, 680f);
            float textHeight = string.IsNullOrEmpty(current.Text) ? 0f : HudKit.Height(current.Text, textStyle, width - 40f);
            float height = 16f + 32f + (textHeight > 0f ? textHeight + 6f : 0f) + 12f;
            var rect = new Rect((HudKit.W - width) / 2f, top, width, height);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            HudKit.Panel(rect, current.Back);
            HudKit.Label(new Rect(rect.x + 20f, rect.y + 14f, width - 40f, 32f), current.Title.ToUpperInvariant(), titleStyle, HudKit.Cream);
            if (textHeight > 0f)
                HudKit.Label(new Rect(rect.x + 20f, rect.y + 50f, width - 40f, textHeight), current.Text, textStyle, HudKit.Cream);
            GUI.color = previous;
            return bottom ? top : rect.yMax + 8f;
        }

        /// <summary>Estado que dura: te persiguen, te buscan, la alarma o la policía en camino, manos arriba.</summary>
        private void DrawStatus(float top)
        {
            string text = null;
            Color back = HudKit.AlarmRed;
            float progress = -1f;
            PoliceForce force = police != null ? police.Force : null;
            HeistState state = heist != null ? heist.State : null;
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered)
            {
                text = "MANOS ARRIBA · MANTENÉ X PARA BAJARLAS";
                back = new Color32(30, 70, 130, 230);
            }
            else if (force != null && force.AnyChasing)
            {
                text = "¡TE PERSIGUE LA POLICÍA!";
            }
            else if (force != null && force.Hunting)
            {
                text = "TE ESTÁN BUSCANDO";
                back = new Color32(170, 92, 20, 230);
            }
            else if (state != null && state.Outcome == HeistOutcome.InProgress && state.Police == PoliceState.Dispatched)
            {
                if (firstEta < 0f) firstEta = Mathf.Max(state.PoliceEta, 1f);
                text = state.PoliceEta < 1f ? "DENUNCIADO · LA POLICÍA ESTÁ LLEGANDO" : $"DENUNCIADO · LA POLICÍA LLEGA EN {Clock(state.PoliceEta)}";
                progress = 1f - Mathf.Clamp01(state.PoliceEta / firstEta);
            }
            else if (state != null && state.Outcome == HeistOutcome.InProgress && state.Police == PoliceState.OnScene)
            {
                text = "LA POLICÍA ESTÁ EN EL LOCAL";
            }
            else if (force != null && force.BlockadeActive && monitor.InCity && (heist.EscapePending || (roles.Role != null && roles.Role.IsRobber)))
            {
                text = $"CERCO · UN POLICÍA CORTA EL PASO · {Clock(force.BlockadeTimer)}";
                back = new Color32(170, 92, 20, 230);
            }
            else if (state != null && state.Outcome == HeistOutcome.InProgress && state.Alarm == AlarmState.Countdown)
            {
                text = $"LA ALARMA SUENA EN {Clock(state.AlarmCountdown)}";
                back = new Color32(170, 92, 20, 230);
            }
            if (state == null || state.Police != PoliceState.Dispatched) firstEta = -1f;
            if (text == null) return;

            GUIStyle style = HudKit.Text(20, true, false, TextAnchor.MiddleCenter);
            float width = Mathf.Max(480f, HudKit.Width(text, style) + 60f);
            float height = progress >= 0f ? 56f : 42f;
            var rect = new Rect((HudKit.W - width) / 2f, top, width, height);
            HudKit.Panel(rect, back);
            HudKit.Label(new Rect(rect.x, rect.y + 6f, width, 30f), text, style, HudKit.Cream);
            if (progress >= 0f)
                HudKit.Bar(new Rect(rect.x + 20f, rect.y + 40f, width - 40f, 6f), progress, HudKit.Cream, new Color(1f, 1f, 1f, 0.25f));
        }

        // ------------------------------------------------------------------ minimapa

        private void DrawMap()
        {
            var frame = new Rect(Margin, Margin, MapSize, MapSize);
            HudKit.Panel(new Rect(frame.x - 3f, frame.y - 3f, frame.width + 6f, frame.height + 6f), new Color32(20, 18, 24, 220), 12);
            GUI.BeginGroup(frame);
            Vector3 me = player.transform.position;
            float k = MapSize / MapMeters;

            HudKit.Fill(new Rect(0, 0, MapSize, MapSize), new Color32(233, 226, 211, 255));
            // Calles (las de la grilla), la peatonal y la avenida
            Color street = Color.white;
            float half = 7.5f;
            float[] xs = streets.StreetXs;
            float[] zs = streets.StreetZs;
            for (int i = 0; i < xs.Length; i++)
            {
                if (xs[i] > avenueWest) continue;
                World(me, k, xs[i] - half, xs[i] + half, -60f, cityNorth + 60f, street);
            }
            foreach (float z in zs)
            {
                bool walkway = z > walkwayZ.x && z < walkwayZ.y;
                World(me, k, -60f, avenueWest, z - half, z + half, walkway ? new Color32(238, 214, 170, 255) : street);
            }
            World(me, k, avenueWest, parkWest, -400f, 800f, street);
            // La costa: parque, barranca, paseo y río; el Puente
            World(me, k, parkWest, cliffWest, -400f, 800f, new Color32(169, 201, 138, 255));
            World(me, k, cliffWest, walkWest, -400f, 800f, new Color32(127, 165, 106, 255));
            World(me, k, walkWest, riverWest, -400f, 800f, new Color32(216, 201, 168, 255));
            World(me, k, riverWest, 3000f, -400f, 800f, new Color32(111, 163, 199, 255));
            World(me, k, parkWest, 3000f, bridgeZ.x, bridgeZ.y, new Color32(201, 198, 192, 255));

            // La ruta del GPS (violeta), debajo de las marcas
            Litoral.Client.Map.BigMap.DrawGpsLine(new Rect(0f, 0f, MapSize, MapSize), w => MapPoint(me, k, w.x, w.z), 4f);

            // Marcas: el kiosco, el reducidor, la policía y vos
            if (heist != null && heist.State != null)
            {
                Vector3 shop = ToUnity(heist.Layout.FrontDoorOutside);
                Marker(me, k, shop, 22f, HudKit.Red, "K", 6);
            }
            if (fence != null && fence.State != null) Marker(me, k, fence.VanPosition, 22f, HudKit.Blue, "$", 11);
            if (bank != null && bank.State != null) Marker(me, k, bank.EntrancePosition, 22f, HudKit.Green, "B", 6);
            if (police != null && police.Force != null)
            {
                for (int i = 0; i < police.Force.Officers.Length; i++)
                {
                    PoliceOfficer officer = police.Force.Officers[i];
                    if (!officer.OnDuty) continue;
                    bool hunting = officer.Mode == OfficerMode.Chase || officer.Mode == OfficerMode.Search || officer.Mode == OfficerMode.Respond;
                    bool blocking = officer.Mode == OfficerMode.Block;
                    Marker(me, k, police.Officers[i].transform.position, hunting || blocking ? 14f : 11f,
                        hunting ? HudKit.Red : blocking ? HudKit.Orange : HudKit.Blue, null, 7, border: true, clampToEdge: hunting || blocking);
                }
            }
            DrawArrow(new Vector2(MapSize / 2f, MapSize / 2f), player.State.FacingYaw, 26f);
            GUI.EndGroup();

            string zone = monitor.InCity ? "la Ciudad" : "el Cordón";
            HudKit.Shadowed(new Rect(frame.x, frame.yMax + 8f, 300f, 18f), $"BARRIO DE PRUEBA · {zone}",
                HudKit.Text(13, true, true), HudKit.Cream);
        }

        private static Vector3 ToUnity(Litoral.Simulation.Mathematics.Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        private static Vector2 MapPoint(Vector3 me, float k, float x, float z) =>
            new Vector2(MapSize / 2f + (x - me.x) * k, MapSize / 2f - (z - me.z) * k);

        private static void World(Vector3 me, float k, float x0, float x1, float z0, float z1, Color color)
        {
            Vector2 a = MapPoint(me, k, x0, z1);
            Vector2 b = MapPoint(me, k, x1, z0);
            var rect = Rect.MinMaxRect(Mathf.Max(a.x, -2f), Mathf.Max(a.y, -2f), Mathf.Min(b.x, MapSize + 2f), Mathf.Min(b.y, MapSize + 2f));
            if (rect.width <= 0f || rect.height <= 0f) return;
            HudKit.Fill(rect, color);
        }

        private static void Marker(Vector3 me, float k, Vector3 where, float size, Color color, string letter, int radius,
            bool border = false, bool clampToEdge = true)
        {
            Vector2 p = MapPoint(me, k, where.x, where.z);
            float inset = size / 2f + 2f;
            bool outside = p.x < inset || p.y < inset || p.x > MapSize - inset || p.y > MapSize - inset;
            if (outside && !clampToEdge) return;
            p.x = Mathf.Clamp(p.x, inset, MapSize - inset);
            p.y = Mathf.Clamp(p.y, inset, MapSize - inset);
            var rect = new Rect(p.x - size / 2f, p.y - size / 2f, size, size);
            if (border) HudKit.Panel(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), Color.white, radius + 2);
            HudKit.Panel(rect, color, radius);
            if (letter != null)
                HudKit.Label(rect, letter, HudKit.Text(13, true, true, TextAnchor.MiddleCenter), Color.white);
        }

        private void DrawArrow(Vector2 center, float yaw, float size)
        {
            if (arrow == null) arrow = MakeArrow();
            Matrix4x4 previous = GUI.matrix;
            // Dentro del grupo del mapa el dibujo se corre (Margin, Margin) antes de escalar: el pivote va en esas coordenadas.
            Vector3 pivot = new Vector3(center.x + Margin, center.y + Margin, 0f);
            GUI.matrix = previous * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, yaw)) * Matrix4x4.Translate(-pivot);
            GUI.DrawTexture(new Rect(center.x - size * 0.42f, center.y - size / 2f, size * 0.84f, size), arrow);
            GUI.matrix = previous;
        }

        /// <summary>Flecha del jugador (punta arriba), oscura con borde blanco.</summary>
        private static Texture2D MakeArrow()
        {
            const int w = 44, h = 52;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            Vector2[] shape = { new Vector2(22, 49), new Vector2(40, 4), new Vector2(22, 15), new Vector2(4, 4) };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float distance = EdgeDistance(p, shape);
                    bool inside = Inside(p, shape);
                    Color color = Color.clear;
                    if (inside) color = distance > 4f ? (Color)HudKit.Dark : Color.white;
                    else if (distance < 1f) color = new Color(1f, 1f, 1f, 1f - distance);
                    texture.SetPixel(x, y, color);
                }
            }
            texture.Apply();
            return texture;
        }

        private static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static float EdgeDistance(Vector2 p, Vector2[] poly)
        {
            float best = float.PositiveInfinity;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        // ------------------------------------------------------------------ rumbo

        /// <summary>Una marca en el rumbo con fondo propio, para que no se pise con la letra que tiene abajo.</summary>
        private static void CompassMark(Rect bar, float x, string label, float width, GUIStyle style, Color color)
        {
            x = Mathf.Clamp(x, bar.x + width / 2f + 4f, bar.xMax - width / 2f - 4f);
            var pill = new Rect(x - width / 2f, bar.y + 4f, width, bar.height - 8f);
            HudKit.Panel(pill, new Color32(20, 18, 24, 235), 14);
            HudKit.Label(pill, label, style, color);
        }

        private void DrawCompass()
        {
            if (view == null) return;
            const float width = 600f;
            var rect = new Rect((HudKit.W - width) / 2f, 26f, width, 36f);
            HudKit.Panel(rect, new Color32(20, 18, 24, 140), 18);
            float yaw = view.transform.eulerAngles.y;
            string[] names = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };
            GUIStyle style = HudKit.Text(15, true, true, TextAnchor.MiddleCenter);
            const float range = 80f;
            for (int i = 0; i < names.Length; i++)
            {
                float delta = Mathf.DeltaAngle(yaw, i * 45f);
                if (Mathf.Abs(delta) > range) continue;
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                Color color = names[i].Length == 1 ? HudKit.Cream : HudKit.CreamDim;
                HudKit.Label(new Rect(x - 20f, rect.y, 40f, rect.height), names[i], style, color);
            }
            // Con el GPS prendido, el rumbo marca por dónde sigue la ruta (violeta) y cuánto falta por la calle.
            var route = Litoral.Client.Map.BigMap.Route;
            if (route.Active && route.Points.Count > 1)
            {
                Vector3 me = player.transform.position;
                int next = 1;
                while (next < route.Points.Count - 1 && new Vector2(route.Points[next].X - me.x, route.Points[next].Z - me.z).magnitude < 6f) next++;
                Vector3 toward = new Vector3(route.Points[next].X, 0f, route.Points[next].Z);
                float heading = Mathf.Atan2(toward.x - me.x, toward.z - me.z) * Mathf.Rad2Deg;
                float delta = Mathf.Clamp(Mathf.DeltaAngle(yaw, heading), -range, range);
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                CompassMark(rect, x, $"▼ GPS {route.Length:0} m", 120f, style, Litoral.Client.Map.BigMap.Violet);
                return;
            }
            // El objetivo: dónde queda y a cuántos metros
            if (Target(out Vector3 target, out _))
            {
                Vector3 me = player.transform.position;
                float heading = Mathf.Atan2(target.x - me.x, target.z - me.z) * Mathf.Rad2Deg;
                float delta = Mathf.Clamp(Mathf.DeltaAngle(yaw, heading), -range, range);
                float x = rect.center.x + delta / range * (width / 2f - 30f);
                float meters = Vector2.Distance(new Vector2(me.x, me.z), new Vector2(target.x, target.z));
                string label = $"▼ {meters:0} m";
                CompassMark(rect, x, label, 90f, style, HudKit.Orange);
            }
        }

        /// <summary>A dónde ir ahora: el reducidor si llevás algo, si no el kiosco (si está abierto).</summary>
        private bool Target(out Vector3 target, out string name)
        {
            target = default;
            name = null;
            if (heist != null && heist.Bag != null && !heist.Bag.Grid.IsEmpty && fence != null && fence.State != null && !NearShop())
            {
                target = fence.VanPosition;
                name = "reducidor";
                return true;
            }
            if (heist != null && heist.State != null && heist.State.Outcome == HeistOutcome.InProgress && monitor.InCity
                && !heist.State.Started)
            {
                target = ToUnity(heist.Layout.FrontDoorOutside);
                name = "kiosco";
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ objetivo y datos (arriba a la derecha)

        private void DrawObjective()
        {
            const float width = 340f;
            float x = HudKit.W - Margin - width;
            float y = Margin;
            y = Card(x, y, width, "OBJETIVO", HudKit.Orange, null, Objective(), null);

            HeistState state = heist != null ? heist.State : null;
            if (state != null)
            {
                bool near = (player.State.Position - heist.Layout.FrontDoorOutside).HorizontalLength < 30f;
                bool busy = state.Started || state.Alarm != AlarmState.Armed || state.Police != PoliceState.None
                    || state.Outcome != HeistOutcome.InProgress;
                if (near || busy)
                {
                    string shop = heist.ShopName.ToUpperInvariant();
                    if (state.Outcome != HeistOutcome.InProgress)
                    {
                        y = Card(x, y + 10f, width, $"{shop} · CERRADO", HudKit.Sky, Clock(Mathf.Max(0f, state.ReopenTimer)),
                            state.Outcome == HeistOutcome.Escaped ? "Te fuiste con lo robado. Vuelve a abrir cuando te alejes." : "Te arrestaron. Vuelve a abrir cuando te alejes.", null);
                    }
                    else
                    {
                        string clock = state.Alarm == AlarmState.Countdown ? Clock(state.AlarmCountdown)
                            : state.Police == PoliceState.Dispatched ? Clock(state.PoliceEta) : null;
                        string lines = "Alarma: " + HeistHud.AlarmText(state) + "\nPolicía: " + HeistHud.PoliceText(state);
                        string small = state.HasKey ? "Llave de la caja fuerte: la tenés vos." : "Llave de la caja fuerte: la tiene el encargado.";
                        y = Card(x, y + 10f, width, state.Started ? $"{shop} · GOLPE EN CURSO" : shop, HudKit.Sky, clock, lines, small);
                    }
                }
            }
            if (fence != null && fence.State != null)
            {
                float distance = Vector3.Distance(player.transform.position, fence.CounterPosition);
                Card(x, y + 10f, width, "REDUCIDOR", HudKit.Sky, $"{distance:0} m", $"Atiende {fence.SpotName}.", null);
            }
        }

        private bool NearShop() => heist != null && heist.State != null
            && (player.State.Position - heist.Layout.FrontDoorOutside).HorizontalLength < 30f;

        private string Objective()
        {
            if (!monitor.InCity) return "Volvé a la Ciudad cruzando el Puente.";
            PoliceForce force = police != null ? police.Force : null;
            if (custody != null && custody.State != null && custody.State.Status == CustodyStatus.Surrendered)
                return "Te rendiste: esperá a que te esposen o bajá las manos (X) y corré.";
            if (force != null && force.AnyChasing) return "Cortá la línea de vista: doblá una esquina, metete en algún lado o agachate.";
            if (force != null && force.Hunting) return "Alejate sin que te vean: te buscan donde te vieron por última vez.";
            if (heist != null && heist.EscapePending)
                return force != null && force.BlockadeActive
                    ? "Un policía corta el Paso: esperá que se levante el cerco, pasalo sin que te vea o vendele al reducidor."
                    : "Cruzá el Paso con vida o vendele lo robado al reducidor para que el golpe cuente.";
            bool robber = roles.Role != null && roles.Role.IsRobber;
            HeistState state = heist != null ? heist.State : null;
            if (state != null && state.Outcome == HeistOutcome.InProgress && state.Started && (NearShop() || heist.Bag.Grid.IsEmpty))
                return state.Police == PoliceState.None ? "Vaciá la caja y salí antes de que llegue la policía." : "Salí y alejate del local antes de que llegue la policía.";
            if (heist != null && !heist.Bag.IsEmpty)
                return heist.Bag.Grid.IsEmpty ? "Ya tenés la plata. Podés seguir robando o volver al Cordón." : "Vendele lo robado al reducidor: está en su furgón.";
            if (!robber) return "Ponete el pasamontañas (mantené P) para poder robar.";
            if (state != null && state.Outcome == HeistOutcome.InProgress) return "Robá el kiosco de la peatonal: entrá, abrí la caja y salí.";
            return "El kiosco está cerrado por ahora. Alejate y volvé más tarde.";
        }

        /// <summary>Tarjeta oscura: título en narrow, reloj opcional a la derecha, texto y una línea chica. Devuelve dónde termina.</summary>
        private static float Card(float x, float y, float width, string title, Color accent, string clock, string text, string small)
        {
            GUIStyle titleStyle = HudKit.Text(12, true, true);
            GUIStyle clockStyle = HudKit.Text(15, true, true, TextAnchor.UpperRight);
            GUIStyle textStyle = HudKit.Text(15, false, false, TextAnchor.UpperLeft, true);
            GUIStyle smallStyle = HudKit.Text(13, false, false, TextAnchor.UpperLeft, true);
            float inner = width - 32f;
            float textHeight = string.IsNullOrEmpty(text) ? 0f : HudKit.Height(text, textStyle, inner);
            float smallHeight = string.IsNullOrEmpty(small) ? 0f : HudKit.Height(small, smallStyle, inner);
            float height = 14f + 16f + 6f + textHeight + (smallHeight > 0f ? 4f + smallHeight : 0f) + 14f;
            var rect = new Rect(x, y, width, height);
            HudKit.Panel(rect, HudKit.Ink);
            if (accent != HudKit.Orange) HudKit.Panel(new Rect(x, y, width, 6f), accent, 3);
            HudKit.Label(new Rect(x + 16f, y + 14f, inner, 16f), SpacedCaps(title), titleStyle, accent);
            if (clock != null) HudKit.Label(new Rect(x + 16f, y + 11f, inner, 18f), clock, clockStyle, accent);
            float row = y + 36f;
            if (textHeight > 0f)
            {
                HudKit.Label(new Rect(x + 16f, row, inner, textHeight), text, textStyle, HudKit.Cream);
                row += textHeight;
            }
            if (smallHeight > 0f) HudKit.Label(new Rect(x + 16f, row + 4f, inner, smallHeight), small, smallStyle, HudKit.CreamDim);
            return rect.yMax;
        }

        private static string SpacedCaps(string text) => text.ToUpperInvariant();

        // ------------------------------------------------------------------ abajo a la izquierda

        private void DrawLog()
        {
            GUIStyle style = HudKit.Text(14, false, false, TextAnchor.UpperLeft);
            GUIStyle clock = HudKit.Text(14, true, false, TextAnchor.UpperLeft);
            float y = HudKit.H - 112f;
            int shown = 0;
            for (int i = log.Count - 1; i >= 0 && shown < LogLines; i--)
            {
                Message message = log[i];
                float age = Time.time - message.Time;
                if (age > LogSeconds) break;
                float alpha = Mathf.Clamp01((LogSeconds - age) / 5f);
                y -= 20f;
                HudKit.Shadowed(new Rect(Margin, y, 50f, 20f), message.Clock, clock, new Color(HudKit.Orange.r, HudKit.Orange.g, HudKit.Orange.b, alpha));
                string line = Capitalized(message.Title);
                HudKit.Shadowed(new Rect(Margin + 46f, y, 380f, 20f), line, style, new Color(1f, 1f, 1f, alpha));
                shown++;
            }
        }

        private static string Capitalized(string title)
        {
            string lower = title.ToLowerInvariant().Replace("¡", "").Replace("!", "");
            return lower.Length == 0 ? lower : char.ToUpperInvariant(lower[0]) + lower.Substring(1);
        }

        private void DrawHealth()
        {
            float y = HudKit.H - Margin - 32f;
            var dot = new Rect(Margin, y + 4f, 10f, 10f);
            HudKit.Panel(dot, HudKit.Green, 5);
            HudKit.Shadowed(new Rect(Margin + 18f, y, 200f, 20f), "VOS", HudKit.Text(15, true, true), HudKit.Cream);
            float health = 1f;
            if (custody != null && custody.State != null && custody.Tuning != null)
                health = custody.State.Health / Mathf.Max(custody.Tuning.MaxHealth, 1f);
            HudKit.Bar(new Rect(Margin, y + 24f, 320f, 10f), health, HudKit.Cream, new Color32(20, 18, 24, 153));
        }

        private void DrawHelp()
        {
            bool unlocked = Cursor.lockState != CursorLockMode.Locked;
            bool open = unlocked || (showHelp && Time.time < helpUntil);
            GUIStyle hint = HudKit.Text(13, true, true);
            if (!open)
            {
                HudKit.Shadowed(new Rect(Margin + 60f, HudKit.H - Margin - 32f, 260f, 20f), "H · CONTROLES", hint, HudKit.CreamDim);
                return;
            }
            string[] lines =
            {
                "WASD moverse · Shift correr · Alt caminar · Espacio saltar",
                "C agacharse · clic derecho apuntar · Q hombro",
                "P (mantener, quieto) pasamontañas · X (mantener) rendirse",
                "E / F (mantener, quieto) acciones junto al objeto",
                "Tab mochila · el reducidor atiende en un furgón",
                unlocked ? "Clic en la pantalla para jugar" : "Esc menú y opciones · F1 robo · F4 volver al barrio · H ocultar",
            };
            GUIStyle style = HudKit.Text(14, false, false);
            float height = 40f + lines.Length * 21f + (unlocked ? 40f : 0f);
            var rect = new Rect(Margin, MapSize + Margin + 40f, 440f, height);
            HudKit.Panel(rect, HudKit.Ink);
            HudKit.Label(new Rect(rect.x + 16f, rect.y + 12f, 400f, 18f), "CONTROLES · BARRIO DE PRUEBA H2.8", HudKit.Text(12, true, true), HudKit.Orange);
            for (int i = 0; i < lines.Length; i++)
                HudKit.Label(new Rect(rect.x + 16f, rect.y + 36f + i * 21f, 420f, 20f), lines[i], style, HudKit.Cream);
            if (unlocked && GUI.Button(new Rect(rect.x + 16f, rect.yMax - 38f, 160f, 28f), "Salir del juego"))
                CommandLine.Quit();
        }

        // ------------------------------------------------------------------ abajo al centro: rol, modo, fama

        private void DrawRoleAndFame()
        {
            CityRole role = roles.Role?.Role ?? (monitor.InCity ? CityRole.Neighbor : CityRole.None);
            string roleName = role == CityRole.Robber ? "LADRÓN" : role == CityRole.Neighbor ? "VECINO" : "SIN ROL";
            Color roleColor = role == CityRole.Robber ? HudKit.Red : role == CityRole.Neighbor ? HudKit.Blue : HudKit.Brown;
            GUIStyle chip = HudKit.Text(14, true, true, TextAnchor.MiddleCenter);
            FameState state = fame != null ? fame.State : null;
            // Como ladrón, cada bono en su cajita con el número (venta al reducidor y botín extra); si no, un aviso.
            bool showBonuses = state != null && fame.RobberInCity;
            string bonus = state == null ? null : showBonuses ? null : "la fama se gana siendo ladrón";
            string[] chips = showBonuses
                ? new[] { $"VENTA +{fame.SaleBonusPercent} %", $"BOTÍN +{fame.ExtraLootPercent} %" }
                : null;

            float roleWidth = HudKit.Width(roleName, chip) + 26f;
            const float gap = 10f;
            float soloWidth = 0f, fameWidth = 0f, bonusWidth = 0f;
            string mode = state == null || state.Solo ? "SOLO" : state.GroupSize == 2 ? "PAREJA" : "GRUPO";
            if (state != null)
            {
                soloWidth = HudKit.Width(mode, chip) + 26f;
                fameWidth = HudKit.Width("FAMA", chip) + 26f + 8f + FameTuning.MaxLevel * 15f;
                if (chips == null) bonusWidth = HudKit.Width(bonus, HudKit.Text(14, true, true)) + 26f;
                else foreach (string c in chips) bonusWidth += HudKit.Width(c, chip) + 26f + gap;
                if (chips != null) bonusWidth -= gap;
            }
            float total = roleWidth + (state != null ? gap + soloWidth + gap + fameWidth + gap + bonusWidth : 0f);
            float x = (HudKit.W - total) / 2f;
            float y = HudKit.H - Margin - 32f;

            HudKit.Panel(new Rect(x, y, roleWidth, 32f), roleColor, 6);
            HudKit.Label(new Rect(x, y, roleWidth, 32f), roleName, chip, HudKit.Cream);
            if (state == null) return;
            x += roleWidth + gap;
            HudKit.Panel(new Rect(x, y, soloWidth, 32f), HudKit.Ink, 6);
            HudKit.Label(new Rect(x, y, soloWidth, 32f), mode, chip, HudKit.Cream);
            x += soloWidth + gap;

            var fameRect = new Rect(x, y, fameWidth, 32f);
            HudKit.Panel(fameRect, HudKit.Ink, 6);
            HudKit.Label(new Rect(x + 13f, y, 60f, 32f), "FAMA", HudKit.Text(14, true, true, TextAnchor.MiddleLeft), HudKit.Cream);
            float boxes = x + 13f + HudKit.Width("FAMA", chip) + 8f;
            for (int i = 0; i < FameTuning.MaxLevel; i++)
            {
                var box = new Rect(boxes + i * 15f, y + 10f, 12f, 12f);
                if (i < state.Level) HudKit.Panel(box, HudKit.Orange, 2);
                else
                {
                    HudKit.Panel(box, HudKit.Orange, 2);
                    HudKit.Panel(new Rect(box.x + 2f, box.y + 2f, 8f, 8f), HudKit.Dark, 1);
                }
            }
            // Cuánto falta para el próximo nivel: una línea fina al pie
            HudKit.Bar(new Rect(fameRect.x + 8f, fameRect.yMax - 5f, fameRect.width - 16f, 3f), fame.Progress, HudKit.Orange, new Color(1f, 1f, 1f, 0.12f));
            x += fameWidth + gap;

            if (chips == null)
            {
                HudKit.Panel(new Rect(x, y, bonusWidth, 32f), HudKit.Ink, 6);
                HudKit.Label(new Rect(x, y, bonusWidth, 32f), bonus, chip, HudKit.CreamDim);
                return;
            }
            foreach (string c in chips)
            {
                float w = HudKit.Width(c, chip) + 26f;
                bool zero = c.Contains("+0 %");
                HudKit.Panel(new Rect(x, y, w, 32f), zero ? HudKit.Ink : HudKit.Orange, 6);
                HudKit.Label(new Rect(x, y, w, 32f), c, chip, zero ? HudKit.CreamDim : HudKit.Dark);
                x += w + gap;
            }
        }

        // ------------------------------------------------------------------ abajo a la derecha: encima y ranuras

        private void DrawSlots()
        {
            const float slot = 72f, gap = 8f;
            float right = HudKit.W - Margin;
            float y = HudKit.H - Margin - slot;
            GUIStyle number = HudKit.Text(12, true, true);
            GUIStyle name = HudKit.Text(13, true, true, TextAnchor.LowerRight);

            // Mochila (Tab)
            Backpack bag = heist != null ? heist.Bag : null;
            var bagRect = new Rect(right - slot, y, slot, slot);
            HudKit.Panel(bagRect, HudKit.Ink, 8);
            HudKit.Label(new Rect(bagRect.x + 8f, bagRect.y + 8f, slot - 16f, 16f), "TAB", number, HudKit.Cream);
            string used = bag != null ? $"{bag.Grid.UsedCells}/{bag.Grid.Width * bag.Grid.Height}" : "";
            HudKit.Label(new Rect(bagRect.x + 8f, bagRect.y + 8f, slot - 16f, slot - 16f), "MOCHILA\n" + used, name, HudKit.Cream);

            // Ranuras de armas y herramientas: vacías hasta que lleguen (H5)
            float x = bagRect.x;
            for (int i = 4; i >= 1; i--)
            {
                x -= slot + gap;
                var rect = new Rect(x, y, slot, slot);
                HudKit.Panel(rect, HudKit.InkSoft, 8);
                HudKit.Label(new Rect(rect.x + 8f, rect.y + 8f, 20f, 16f), i.ToString(), number, HudKit.CreamDim);
            }

            // Encima: efectivo y objetos
            if (bag == null) return;
            string money = "ENCIMA · " + HudKit.Money(bag.TotalValue);
            string detail = $"efectivo {HudKit.Money(bag.Cash)} · {bag.Grid.Count} objetos";
            GUIStyle big = HudKit.Text(18, true, false, TextAnchor.UpperRight);
            GUIStyle small = HudKit.Text(13, false, false, TextAnchor.UpperRight);
            float width = Mathf.Max(HudKit.Width(money, big), HudKit.Width(detail, small)) + 32f;
            var card = new Rect(right - width, y - 64f, width, 56f);
            HudKit.Panel(card, bag.IsEmpty ? HudKit.Ink : new Color32(242, 161, 74, 230), 8);
            Color ink = bag.IsEmpty ? HudKit.Cream : HudKit.Dark;
            HudKit.Label(new Rect(card.x + 16f, card.y + 8f, width - 32f, 22f), money, big, ink);
            HudKit.Label(new Rect(card.x + 16f, card.y + 32f, width - 32f, 18f), detail, small, ink);

            // La cuenta del banco: plata limpia (H3.1)
            if (bank == null || bank.State == null) return;
            bool open = bank.State.Account.IsOpen;
            string account = open ? "CUENTA · " + HudKit.Money(bank.State.Account.Balance) : "SIN CUENTA EN EL BANCO";
            string note = open ? "plata limpia · se carga lavando" : "se abre como vecino, en la ventanilla";
            float accountWidth = Mathf.Max(HudKit.Width(account, big), HudKit.Width(note, small)) + 32f;
            var accountCard = new Rect(right - accountWidth, card.y - 64f, accountWidth, 56f);
            HudKit.Panel(accountCard, open ? HudKit.GoodBack : HudKit.InkSoft, 8);
            HudKit.Label(new Rect(accountCard.x + 16f, accountCard.y + 8f, accountWidth - 32f, 22f), account, big, open ? HudKit.Cream : HudKit.CreamDim);
            HudKit.Label(new Rect(accountCard.x + 16f, accountCard.y + 32f, accountWidth - 32f, 18f), note, small, HudKit.CreamDim);
        }

        // ------------------------------------------------------------------ acción larga (abajo al centro)

        private void DrawLongAction()
        {
            string label = null;
            float progress = 0f;
            Color fill = HudKit.Orange;
            PlayerRole role = roles.Role;
            if (police != null && police.Force != null && police.Force.ArrestProgress > 0f && police.Tuning != null)
            {
                label = "TE ESTÁN ESPOSANDO";
                progress = police.Force.ArrestProgress / Mathf.Max(police.Tuning.ArrestSeconds, 0.01f);
                fill = HudKit.Red;
            }
            else if (custody != null && custody.State != null && custody.State.HoldInProgress)
            {
                label = custody.State.Status == CustodyStatus.Free ? "LEVANTANDO LAS MANOS…" : "BAJANDO LAS MANOS…";
                progress = custody.State.HoldProgress;
            }
            else if (role != null && role.MaskInProgress)
            {
                label = role.MaskOn ? "SACÁNDOTE EL PASAMONTAÑAS…" : "PONIÉNDOTE EL PASAMONTAÑAS…";
                progress = role.MaskProgress;
            }
            else if (heist != null && heist.State != null && heist.State.Active != null)
            {
                label = HeistHud.ActionName(heist.State.ActiveAction).ToUpperInvariant() + "…";
                progress = heist.State.Active.Progress;
            }
            else if (fence != null && fence.State != null && fence.State.Collect != null && fence.State.Collect.Active)
            {
                label = "JUNTANDO LA PLATA…";
                progress = fence.State.Collect.Progress;
            }
            else if (bank != null && bank.State != null && bank.State.Withdrawing != null && bank.State.Withdrawing.Active)
            {
                label = "EL CAJERO CUENTA LA PLATA…";
                progress = bank.State.Withdrawing.Progress;
                fill = HudKit.Green;
            }
            if (label == null) return;
            const float width = 300f;
            float x = (HudKit.W - width) / 2f;
            float y = HudKit.H * 0.78f;
            HudKit.Shadowed(new Rect(x - 100f, y, width + 200f, 20f), label, HudKit.Text(14, true, true, TextAnchor.UpperCenter), HudKit.Cream);
            HudKit.Bar(new Rect(x, y + 24f, width, 8f), progress, fill, new Color32(20, 18, 24, 153));
        }

        private static string Clock(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return $"{total / 60}:{total % 60:00}";
        }
    }
}
