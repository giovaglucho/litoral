using Litoral.Simulation.Parador;
using UnityEngine;

namespace Litoral.Client.Parador
{
    /// <summary>
    /// El plato de la ruleta sobre la mesa de la timba (y la misma rueda dibujada en la ventana): gira, la bolilla corre al
    /// revés por el borde, frena y cae en la casilla del número que salió. La cara se dibuja al arrancar (sin archivos).
    /// Ángulos en grados: el plato gira <see cref="WheelAngle"/> (positivo, como las agujas del reloj visto de arriba); la
    /// bolilla está en <see cref="BallAngle"/> (contra las agujas, desde el este).
    /// </summary>
    public sealed class RouletteWheel : MonoBehaviour
    {
        public const float Radius = 0.4f;
        /// <summary>Partes del radio: por dónde corre la bolilla y dónde están las casillas.</summary>
        public const float TrackRadius = 0.89f, PocketRadius = 0.74f;
        private const float IdleSpeed = 12f;

        [SerializeField] private Transform plate;
        [SerializeField] private Transform ball;
        [Tooltip("La cara del plato (la genera la escena con DrawFace); si falta se dibuja al arrancar")]
        [SerializeField] private Texture2D faceTexture;

        private static Texture2D face;

        private float spinStart = -1f, spinSeconds;
        private float wheelFrom, wheelTurn;
        private float ballFrom, ballTurn;
        private int pocket;

        public float WheelAngle { get; private set; }
        public float BallAngle { get; private set; }
        /// <summary>A qué parte del radio está la bolilla (de <see cref="PocketRadius"/> a <see cref="TrackRadius"/>).</summary>
        public float BallRadius { get; private set; } = PocketRadius;
        public bool Spinning => spinStart >= 0f;

        /// <summary>La cara del plato: casillas rojas, negras y el cero verde, en el orden de la rueda.</summary>
        public Texture2D FaceTexture => faceTexture != null ? faceTexture : face != null ? face : face = DrawFace(512);

        /// <summary>Ángulo de la casilla <paramref name="index"/> (en el orden de la rueda) sobre el plato, sin girar.</summary>
        public static float PocketAngle(int index) => index * 360f / 37f;

        public static int IndexOf(int number) => System.Array.IndexOf(RouletteSystem.WheelOrder, number);

        private void Awake()
        {
            if (plate != null)
            {
                var filter = plate.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh == null) filter.sharedMesh = Disc(48);
                var renderer = plate.GetComponent<MeshRenderer>();
                if (renderer != null && faceTexture == null)
                {
                    Material material = renderer.material;
                    material.SetTexture("_BaseMap", FaceTexture);
                    material.mainTexture = FaceTexture;
                }
            }
            pocket = Random.Range(0, 37);
            Place();
        }

        /// <summary>Arranca un tiro que termina con la bolilla en <paramref name="number"/> a los <paramref name="seconds"/> s.</summary>
        public void Spin(int number, float seconds)
        {
            spinStart = Time.time;
            spinSeconds = Mathf.Max(0.5f, seconds);
            pocket = Mathf.Max(0, IndexOf(number));
            wheelFrom = WheelAngle;
            wheelTurn = 540f + 90f * Random.value;
            ballFrom = BallAngle;
            // La bolilla da varias vueltas al revés y termina justo sobre la casilla (el plato también se movió).
            float end = PocketAngle(pocket) - (wheelFrom + wheelTurn);
            float turns = 1440f;
            ballTurn = turns + Mathf.Repeat(ballFrom - end, 360f);
        }

        private void Update()
        {
            if (Spinning)
            {
                float u = Mathf.Clamp01((Time.time - spinStart) / spinSeconds);
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                WheelAngle = wheelFrom + wheelTurn * ease;
                BallAngle = ballFrom - ballTurn * (1f - Mathf.Pow(1f - u, 2.2f));
                BallRadius = u < 0.7f ? TrackRadius : Mathf.Lerp(TrackRadius, PocketRadius, Mathf.SmoothStep(0f, 1f, (u - 0.7f) / 0.22f));
                if (u >= 1f)
                {
                    spinStart = -1f;
                    BallRadius = PocketRadius;
                }
            }
            else
            {
                // Quieta, la rueda gira despacio con la bolilla en su casilla.
                WheelAngle += IdleSpeed * Time.deltaTime;
                BallAngle = PocketAngle(pocket) - WheelAngle;
                BallRadius = PocketRadius;
            }
            Place();
        }

        private void Place()
        {
            if (Spinning == false) BallAngle = PocketAngle(pocket) - WheelAngle;
            if (plate != null) plate.localRotation = Quaternion.Euler(0f, WheelAngle, 0f);
            if (ball != null)
            {
                float a = BallAngle * Mathf.Deg2Rad;
                float r = BallRadius * Radius;
                ball.localPosition = new Vector3(Mathf.Cos(a) * r, 0.022f, Mathf.Sin(a) * r);
            }
        }

        /// <summary>Disco plano mirando arriba, con la cara mapeada en círculo (el ángulo de la textura = el del plato).</summary>
        public static Mesh Disc(int segments)
        {
            var vertices = new Vector3[segments + 1];
            var uvs = new Vector2[segments + 1];
            var triangles = new int[segments * 3];
            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                vertices[i + 1] = new Vector3(Mathf.Cos(a) * Radius, 0f, Mathf.Sin(a) * Radius);
                uvs[i + 1] = new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a));
                // Mirando arriba (Unity: horario visto desde la cara).
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % segments + 1;
                triangles[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Plato de la ruleta", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Texture2D DrawFace(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Cara de la ruleta", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            var wood = new Color(0.32f, 0.17f, 0.08f, 1f);
            var woodLight = new Color(0.55f, 0.33f, 0.16f);
            var redPocket = new Color(0.68f, 0.09f, 0.07f);
            var blackPocket = new Color(0.07f, 0.07f, 0.08f);
            var greenPocket = new Color(0.05f, 0.45f, 0.17f);
            var line = new Color(0.9f, 0.86f, 0.74f);
            var brass = new Color(0.78f, 0.62f, 0.28f);
            float sector = 360f / 37f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float angle = Mathf.Repeat(Mathf.Atan2(v, u) * Mathf.Rad2Deg + sector / 2f, 360f);
                    int index = Mathf.Min(36, Mathf.FloorToInt(angle / sector));
                    float within = angle - index * sector;
                    Color c;
                    if (r > 1f) c = Color.clear;                                         // fuera del plato (la ventana lo dibuja girando)
                    else if (r > 0.96f) c = new Color(wood.r * 0.8f, wood.g * 0.8f, wood.b * 0.8f, 1f);
                    else if (r > 0.92f) c = woodLight;
                    else if (r > 0.86f) c = wood;                                       // pista de la bolilla
                    else if (r > 0.85f || (r < 0.63f && r > 0.62f)) c = line;          // bordes del anillo
                    else if (r > 0.62f)
                    {
                        int n = RouletteSystem.WheelOrder[index];
                        c = n == 0 ? greenPocket : RouletteSystem.IsRed(n) ? redPocket : blackPocket;
                        if (within < 0.35f || within > sector - 0.35f) c = line;        // separadores
                    }
                    else if (r > 0.14f) c = Color.Lerp(woodLight, wood, (r - 0.14f) / 0.48f);
                    else c = brass;
                    // Rayos de bronce del centro
                    if (r < 0.4f && r > 0.12f)
                    {
                        float spoke = Mathf.Repeat(angle, 90f);
                        if (spoke < 2.5f || spoke > 87.5f) c = brass;
                    }
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }
    }
}
