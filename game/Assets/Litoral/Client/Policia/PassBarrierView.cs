using Litoral.Client.Characters;
using Litoral.Client.Interface;
using Litoral.Client.Inventory;
using Litoral.Client.Red;
using Litoral.Client.Roles;
using Litoral.Net;
using Litoral.Simulation.Police;
using Litoral.Simulation.World;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>
    /// F3 parte D: la barrera del Paso en la ventana. Arma el poste y el brazo (rayado rojo y blanco) junto a la línea del
    /// Paso, lo sube y lo baja según lo que dice el servidor, y al policía de turno al lado del poste le ofrece bajarla con
    /// E. Baja, el propio ladrón choca con la línea también en la predicción (como el servidor). La agrega
    /// <see cref="NetClientHost"/>.
    /// </summary>
    [DefaultExecutionOrder(12)]
    public sealed class PassBarrierView : MonoBehaviour
    {
        /// <summary>Dónde va el poste: m desde el extremo A hacia B y m hacia adentro de la Ciudad (los mismos en el servidor).</summary>
        public const float PostAlong = 1.7f;
        public const float PostInward = 1.2f;

        private const float ArmHeight = 1.05f;
        private const float RaisedAngle = 82f;

        private NetClientHost host;
        private PlayerCharacter player;
        private KeyboardMouseInput keyboard;
        private PlayerRoleController roles;
        private Transform pivot;
        private Vector3 hinge;
        private Vector3 axis;
        private Vector3 armDirection;
        private float angle = RaisedAngle;
        private bool wasDown;
        private float waitingSince = -100f;
        private Camera view;
        private Material template;

        public static PassBarrierView Instance { get; private set; }

        /// <summary>La barrera según el servidor (null hasta que se arma).</summary>
        public PassBarrier Barrier { get; private set; }

        /// <summary>Títere: pide bajarla en el próximo cuadro.</summary>
        public bool PuppetLower { get; set; }

        public string MessageTitle { get; private set; }
        public string MessageText { get; private set; }
        public bool MessageGood { get; private set; }
        public float MessageTime { get; private set; } = -100f;

        private PoliceTuning Tuning => PoliceDesk.Instance != null ? PoliceDesk.Instance.Tuning : null;
        private bool Police => roles != null && roles.Role != null && roles.Role.IsPolice;

        /// <summary>La misma barrera que arma el servidor para este Paso.</summary>
        public static PassBarrier Create(CityPass pass) => PassBarrier.ForPass(pass, PostAlong, PostInward);

        /// <summary>El policía está al lado del poste (con el menú de la barrera).</summary>
        public bool MenuOpen => Barrier != null && Police && player != null && Tuning != null &&
            Barrier.Near(player.transform.position.ToSimulation(), Tuning) && !ModalUi.Open;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            host = GetComponent<NetClientHost>();
            player = FindAnyObjectByType<PlayerCharacter>();
            keyboard = FindAnyObjectByType<KeyboardMouseInput>();
            roles = FindAnyObjectByType<PlayerRoleController>();
            var monitor = FindAnyObjectByType<Litoral.Client.Barrio.PassMonitor>();
            if (monitor == null) return;
            Barrier = Create(monitor.Pass);
            Build();
        }

        /// <summary>El poste gris y el brazo rayado, con la bisagra arriba del poste.</summary>
        private void Build()
        {
            var root = new GameObject("Barrera del Paso").transform;
            Vector3 post = Barrier.Post.ToUnity();
            Vector3 a = Barrier.A.ToUnity();
            Vector3 b = Barrier.B.ToUnity();
            armDirection = b - a;
            armDirection.y = 0f;
            float span = armDirection.magnitude;
            armDirection /= span;
            axis = Vector3.Cross(Vector3.up, armDirection).normalized;
            Vector3 ground = Ground(post);
            Part(root, "Poste", PrimitiveType.Cube, ground + Vector3.up * (ArmHeight + 0.1f) * 0.5f,
                new Vector3(0.22f, ArmHeight + 0.1f, 0.22f), new Color(0.22f, 0.23f, 0.25f), Quaternion.LookRotation(armDirection));
            Part(root, "Caja", PrimitiveType.Cube, ground + Vector3.up * 0.45f - armDirection * 0.25f,
                new Vector3(0.45f, 0.9f, 0.4f), new Color(0.85f, 0.62f, 0.12f), Quaternion.LookRotation(armDirection));
            hinge = ground + Vector3.up * ArmHeight;
            pivot = new GameObject("Brazo").transform;
            pivot.SetParent(root, false);
            pivot.position = hinge;
            pivot.rotation = Quaternion.LookRotation(armDirection);
            // El brazo cruza de la baranda de un lado a la del otro (hasta 1 m antes del extremo B).
            float length = Mathf.Max(2f, span - PostAlong - 1f);
            const float segment = 0.6f;
            int count = Mathf.CeilToInt(length / segment);
            for (int i = 0; i < count; i++)
            {
                float start = i * segment;
                float piece = Mathf.Min(segment, length - start);
                Transform part = Part(pivot, "Tramo", PrimitiveType.Cube, Vector3.zero, new Vector3(0.09f, 0.12f, piece),
                    i % 2 == 0 ? new Color(0.78f, 0.1f, 0.08f) : new Color(0.93f, 0.93f, 0.9f), Quaternion.identity);
                part.localPosition = new Vector3(0f, 0f, start + piece * 0.5f);
            }
            Apply();
        }

        private static Vector3 Ground(Vector3 at)
        {
            if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore)) return hit.point;
            return at;
        }

        private Transform Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 size, Color color,
            Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>()); // choca en la simulación (la fila de postes), no en la física de Unity
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = size;
            Renderer renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = Paint(color);
            return go.transform;
        }

        /// <summary>
        /// Un material liso de ese color. Se copia uno de la escena con el sombreado de siempre (el de los cubos de Unity
        /// no viene en la build y se vería violeta).
        /// </summary>
        private Material Paint(Color color)
        {
            if (template == null)
            {
                foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    Material m = r.sharedMaterial;
                    if (m != null && m.shader != null && m.shader.name == "Universal Render Pipeline/Lit") { template = m; break; }
                }
            }
            var paint = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            paint.name = "Barrera";
            if (paint.HasProperty("_BaseMap")) paint.SetTexture("_BaseMap", null);
            if (paint.HasProperty("_BumpMap")) paint.SetTexture("_BumpMap", null);
            if (paint.HasProperty("_MetallicGlossMap")) paint.SetTexture("_MetallicGlossMap", null);
            if (paint.HasProperty("_BaseColor")) paint.SetColor("_BaseColor", color);
            if (paint.HasProperty("_Smoothness")) paint.SetFloat("_Smoothness", 0.35f);
            paint.color = color;
            return paint;
        }

        private void Apply()
        {
            if (pivot == null) return;
            pivot.rotation = Quaternion.AngleAxis(-angle, axis) * Quaternion.LookRotation(armDirection);
        }

        private void Update()
        {
            if (Barrier == null || host == null) return;
            PoliceView police = host.Police;
            if (police != null) Barrier.Mirror(police.BarrierLeft, police.BarrierCooldown);
            float target = Barrier.Down ? 0f : RaisedAngle;
            angle = Mathf.MoveTowards(angle, target, 70f * Time.deltaTime);
            Apply();
            if (Barrier.Down != wasDown)
            {
                wasDown = Barrier.Down;
                waitingSince = -100f;
                Debug.Log($"[Red] barrera {(Barrier.Down ? "baja" : "arriba")} en {Barrier.Name}");
                if (Barrier.Down && roles.Role != null && roles.Role.IsRobber && !Police && Near(25f))
                    Say("BARRERA BAJA", $"La policía cerró el Paso: no se cruza por {Mathf.CeilToInt(Barrier.DownLeft)} s.", false);
                else if (Barrier.Down && Police && Near(4f)) Say("BAJASTE LA BARRERA", $"Los ladrones no cruzan el Paso por {Mathf.CeilToInt(Barrier.DownLeft)} s.", true);
            }
            bool use = PuppetLower || (MenuOpen && keyboard != null && keyboard.Active && !keyboard.Frozen && Input.GetKeyDown(MenuCursor.UseKey));
            PuppetLower = false;
            if (use && Police && !Barrier.Down && Barrier.CooldownLeft <= 0f && Time.unscaledTime - waitingSince > 1f)
            {
                waitingSince = Time.unscaledTime;
                host.RequestPolice(PoliceRequestKind.Barrier);
                Debug.Log("[Red] pide bajar la barrera");
            }
        }

        private bool Near(float meters)
        {
            if (player == null) return false;
            Vector3 d = player.transform.position - Barrier.Post.ToUnity();
            d.y = 0f;
            return d.magnitude <= meters;
        }

        private void Say(string title, string text, bool good)
        {
            MessageTitle = title;
            MessageText = text;
            MessageGood = good;
            MessageTime = Time.time;
        }

        private void OnGUI()
        {
            if (!MenuOpen) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector3 screen = view.WorldToScreenPoint(hinge + Vector3.up * 0.6f);
            if (screen.z <= 0f) return;
            HudKit.Begin();
            string detail;
            bool enabled = false;
            if (Barrier.Down) detail = $"baja: sube en {Mathf.CeilToInt(Barrier.DownLeft)} s";
            else if (Barrier.CooldownLeft > 0f) detail = $"se puede bajar de nuevo en {Mathf.CeilToInt(Barrier.CooldownLeft)} s";
            else
            {
                enabled = true;
                detail = Tuning != null ? $"cierra el Paso a los ladrones por {Mathf.RoundToInt(Tuning.BarrierSeconds)} s" : "";
            }
            Rect rect = ObjectMenu.Open(screen, "Barrera del Paso", 1, enabled ? 0 : 1);
            ObjectMenu.Row(rect, ObjectMenu.FirstRow(rect), true, "Bajar la barrera", detail, enabled);
        }
    }
}
