using System.Collections.Generic;
using Litoral.Client;
using Litoral.Client.Characters;
using Litoral.Client.Heists;
using Litoral.Simulation.Heists;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H2.3: arma adentro del kiosco del barrio (el cascarón hueco lo modela tools/blender/barrio_modelo.py)
    /// los muebles, las puertas que se abren, el panel de alarma, los empleados, los clientes y las marcas del golpe.
    /// Usa los ejes del local que exporta Blender (Marca_Comercio_1_Kiosco_O/X/Y): X a lo largo del frente,
    /// Y hacia adentro y Z arriba, con el origen en la línea de edificación a la altura de la vereda.
    /// Medidas del cascarón: 7,2 m de frente, 14 m de fondo, salón hasta Y 8, depósito detrás y pasillo lateral
    /// (X 7,2 a 9) con la puerta de servicio entre Y 10,6 y 11,6.
    /// </summary>
    public static class KioskInteriorBuilder
    {
        public const string MarkName = "Comercio_1_Kiosco";
        private const float Height = 3.4f;

        public sealed class Parts
        {
            public ShopSite Site;
            public Renderer PanelLamp;
            public Light PanelLight;
            public FixtureView ServiceDoor;
            public HandsUpPose[] EmployeeHands;
            public NpcCharacter[] Customers;
            public HandsUpPose[] CustomerHands;
            public Transform Root;
        }

        private static Transform root;
        private static SceneMaterials m;

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SimulationRunner runner,
            SceneMaterials materials)
        {
            m = materials;
            Vector3 origin = Mark(neighborhood, MarkName + "_O").position;
            Vector3 alongFront = (Mark(neighborhood, MarkName + "_X").position - origin).normalized;
            Vector3 inward = (Mark(neighborhood, MarkName + "_Y").position - origin).normalized;
            root = new GameObject("Kiosco (interior y golpe)").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(inward, Vector3.up));
            if (Vector3.Dot(root.right, alongFront) < 0.99f)
            {
                throw new System.InvalidOperationException("[Litoral] Los ejes del kiosco no coinciden con los de Blender");
            }

            var parts = new Parts { Root = root };
            var site = new GameObject("Marcas del golpe").AddComponent<ShopSite>();
            site.transform.SetParent(root, false);
            site.ShopName = "Kiosco";
            parts.Site = site;

            BuildSalon(site);
            BuildStorage(site);
            parts.ServiceDoor = BuildServiceDoor(site);
            BuildPanel(parts, site);
            BuildLights();
            BuildPeople(parts, site, characterPrefab, runner);

            site.Rooms.Add(new ShopSite.Room
            {
                Name = "Salón", Min = Point(site, "Salón (min)", 0.2f, 0.2f, -0.2f), Max = Point(site, "Salón (max)", 7.0f, 8.0f, Height),
            });
            site.Rooms.Add(new ShopSite.Room
            {
                Name = "Depósito", Min = Point(site, "Depósito (min)", 0.2f, 8.2f, -0.2f), Max = Point(site, "Depósito (max)", 7.0f, 13.8f, Height),
            });
            site.FrontDoorOutside = Point(site, "Puerta (afuera)", 5.2f, -1.2f);
            site.FrontDoorInside = Point(site, "Puerta (adentro)", 5.2f, 0.9f);
            site.ServiceDoorOutside = Point(site, "Puerta de servicio (afuera)", 8.1f, 11.1f);
            site.ServiceDoorInside = Point(site, "Puerta de servicio (adentro)", 6.3f, 11.1f);
            site.Panel = Point(site, "Panel (donde pararse)", 6.5f, -0.8f);
            site.FleePoint = Point(site, "Hasta dónde corre el cliente", -26f, -1.6f);
            site.PoliceSpawn = Point(site, "Llegada del policía", -48f, -7.5f, 0.4f);
            return parts;
        }

        // ------------------------------------------------------------------ salón

        private static void BuildSalon(ShopSite site)
        {
            Material wood = m.Tiled("Ciudad_Madera_Marron", 1f, 3.6f, 1f);
            Material top = m.City("Ciudad_Hormigon");
            // Mostrador en L: frente de X 1,2 a 5,2 y vuelta contra el lado oeste; se pasa por el lado este.
            Box(root, "Mostrador", 3.2f, 4.9f, 0.5f, 4.0f, 0.6f, 1.0f, wood);
            Box(root, "Mostrador (tapa)", 3.2f, 4.9f, 1.03f, 4.1f, 0.7f, 0.06f, top);
            Box(root, "Mostrador (vuelta)", 1.5f, 5.9f, 0.5f, 0.6f, 1.4f, 1.0f, wood);
            Box(root, "Mostrador (vuelta, tapa)", 1.5f, 5.9f, 1.03f, 0.7f, 1.5f, 0.06f, top);
            Box(root, "Exhibidor de golosinas", 2.6f, 4.75f, 1.25f, 1.8f, 0.25f, 0.4f, m.Plain("Exhibidor", new Color(0.75f, 0.1f, 0.08f)));
            Products(root, new Vector3(2.6f, 4.75f, 1.45f), 1.7f, 0.18f, 0.08f, 11);

            // Caja registradora sobre el mostrador; el cajón sale hacia el lado del empleado.
            Transform register = Group(root, "Caja registradora", 4.4f, 4.95f, 1.06f);
            Box(register, "Cuerpo", 0f, 0f, 0.12f, 0.44f, 0.38f, 0.2f, m.City("Ciudad_Plastico_Negro"));
            Box(register, "Pantalla", 0f, -0.1f, 0.34f, 0.28f, 0.04f, 0.16f, m.City("Ciudad_Plastico_Blanco"));
            Transform drawer = Group(register, "Cajón", 0f, 0.02f, 0.03f);
            Box(drawer, "Bandeja", 0f, 0f, 0f, 0.42f, 0.36f, 0.06f, m.City("Ciudad_Metal"));
            GameObject cash = Box(drawer, "Billetes", 0f, 0f, 0.035f, 0.34f, 0.28f, 0.02f, m.Plain("Billetes", new Color(0.35f, 0.55f, 0.4f)));
            Dynamic(register);
            Fixture(site, "caja", HeistSpotKind.Register, 4.4f, 5.85f, View(drawer, new Vector3(0f, 0f, 0.26f), Vector3.zero, null, cash));

            // Estantes contra la pared del depósito, detrás del mostrador
            Shelves(root, "Estante", new Vector3(4.4f, 7.75f, 0f), 4.2f, 0.4f, 180f, 3);
            Shelves(root, "Estante", new Vector3(6.75f, 4.6f, 0f), 2.4f, 0.4f, 270f, 5);
            Box(root, "Heladera", 6.55f, 1.6f, 0.95f, 0.8f, 1.4f, 1.9f, m.City("Ciudad_Plastico_Blanco"));
            Box(root, "Heladera (puerta)", 6.13f, 1.6f, 1.0f, 0.04f, 1.2f, 1.6f, m.City("Ciudad_Vidriera"));

            // Vitrinas contra la pared oeste: celulares y relojes
            DisplayCase(site, "vitrina-1", 2.0f, new Color(0.08f, 0.08f, 0.1f), new Color(0.6f, 0.62f, 0.66f));
            DisplayCase(site, "vitrina-2", 3.9f, new Color(0.75f, 0.62f, 0.3f), new Color(0.55f, 0.15f, 0.1f));
        }

        private static void DisplayCase(ShopSite site, string id, float y, Color itemA, Color itemB)
        {
            Transform unit = Group(root, "Vitrina " + id, 0.55f, y, 0f);
            Box(unit, "Mueble", 0f, 0f, 0.4f, 0.6f, 1.6f, 0.8f, m.Tiled("Ciudad_Madera_Blanca", 1f, 1.6f, 0.8f));
            Box(unit, "Base del vidrio", 0f, 0f, 0.82f, 0.58f, 1.58f, 0.04f, m.Plain("Paño", new Color(0.12f, 0.16f, 0.32f), 0.1f));
            var contents = new GameObject("Contenido").transform;
            contents.SetParent(unit, false);
            for (int i = 0; i < 6; i++)
            {
                GameObject item = Box(contents, "Objeto", (i % 2 == 0 ? -0.12f : 0.12f), -0.6f + i * 0.24f, 0.86f,
                    0.14f, 0.08f, 0.02f, m.Plain(i % 3 == 0 ? "Objeto (claro)" : "Objeto (oscuro)", i % 3 == 0 ? itemB : itemA, 0.7f));
                Object.DestroyImmediate(item.GetComponent<Collider>());
            }
            Material frame = m.City("Ciudad_Aluminio");
            Material glass = m.Glass("Vidrio de vitrina", new Color(0.75f, 0.85f, 0.9f, 0.22f));
            // La tapa de vidrio gira sobre una bisagra del lado de la pared; si se rompe, desaparece.
            Transform lid = Group(unit, "Tapa (bisagra)", -0.29f, 0f, 1.12f);
            var glassGroup = new GameObject("Vidrios").transform;
            glassGroup.SetParent(lid, false);
            Pane(glassGroup, "Vidrio (arriba)", 0.29f, 0f, 0f, 0.58f, 1.58f, 0.01f, glass);
            Pane(glassGroup, "Vidrio (frente)", 0.58f, 0f, -0.14f, 0.01f, 1.58f, 0.28f, glass);
            Pane(glassGroup, "Vidrio (lado)", 0.29f, -0.79f, -0.14f, 0.58f, 0.01f, 0.28f, glass);
            Pane(glassGroup, "Vidrio (lado)", 0.29f, 0.79f, -0.14f, 0.58f, 0.01f, 0.28f, glass);
            Box(unit, "Marco", 0.3f, 0f, 1.12f, 0.03f, 1.6f, 0.03f, frame);
            Box(unit, "Marco", 0.3f, 0f, 0.84f, 0.03f, 1.6f, 0.03f, frame);
            Dynamic(unit);
            Fixture(site, id, HeistSpotKind.DisplayCase, 1.35f, y,
                View(lid, Vector3.zero, new Vector3(0f, 0f, 55f), glassGroup.gameObject, contents.gameObject));
        }

        // ------------------------------------------------------------------ depósito

        private static void BuildStorage(ShopSite site)
        {
            // Gabinete metálico contra la pared oeste, con la puerta hacia el este
            Transform cabinet = Group(root, "Gabinete", 0.5f, 9.6f, 0f);
            Material metal = m.Plain("Chapa gris", new Color(0.42f, 0.45f, 0.43f), 0.45f);
            Box(cabinet, "Fondo", -0.2f, 0f, 0.95f, 0.06f, 1.2f, 1.9f, metal);
            Box(cabinet, "Lado", 0f, -0.58f, 0.95f, 0.46f, 0.04f, 1.9f, metal);
            Box(cabinet, "Lado", 0f, 0.58f, 0.95f, 0.46f, 0.04f, 1.9f, metal);
            Box(cabinet, "Techo", 0f, 0f, 1.88f, 0.46f, 1.2f, 0.04f, metal);
            Box(cabinet, "Piso", 0f, 0f, 0.05f, 0.46f, 1.2f, 0.1f, metal);
            Box(cabinet, "Estante", 0f, 0f, 0.7f, 0.42f, 1.14f, 0.02f, metal);
            Box(cabinet, "Estante", 0f, 0f, 1.3f, 0.42f, 1.14f, 0.02f, metal);
            var contents = new GameObject("Contenido").transform;
            contents.SetParent(cabinet, false);
            Box(contents, "Caja de tarjetas", 0f, -0.25f, 0.8f, 0.3f, 0.4f, 0.18f, m.Plain("Caja azul", new Color(0.1f, 0.25f, 0.6f)));
            Box(contents, "Lata de cambio", 0f, 0.3f, 0.8f, 0.2f, 0.2f, 0.18f, m.City("Ciudad_Metal"));
            Box(contents, "Biblioratos", 0f, 0f, 1.45f, 0.3f, 0.7f, 0.28f, m.Plain("Bibliorato", new Color(0.55f, 0.12f, 0.1f)));
            Transform hinge = Group(cabinet, "Puerta (bisagra)", 0.24f, -0.6f, 0f);
            Box(hinge, "Puerta", 0f, 0.6f, 0.95f, 0.03f, 1.2f, 1.86f, metal);
            Box(hinge, "Manija", 0.04f, 1.08f, 1.0f, 0.03f, 0.03f, 0.2f, m.City("Ciudad_Aluminio"));
            Dynamic(cabinet);
            Fixture(site, "gabinete", HeistSpotKind.Cabinet, 1.3f, 9.6f,
                View(hinge, Vector3.zero, new Vector3(0f, 100f, 0f), null, contents.gameObject));

            // Caja fuerte contra la pared del fondo, con la puerta hacia el salón
            Transform safe = Group(root, "Caja fuerte", 3.0f, 13.35f, 0f);
            Material steel = m.Plain("Acero verde", new Color(0.12f, 0.2f, 0.16f), 0.6f);
            Box(safe, "Cuerpo (fondo)", 0f, 0.3f, 0.5f, 0.84f, 0.1f, 1.0f, steel);
            Box(safe, "Cuerpo (lado)", -0.4f, 0f, 0.5f, 0.06f, 0.7f, 1.0f, steel);
            Box(safe, "Cuerpo (lado)", 0.4f, 0f, 0.5f, 0.06f, 0.7f, 1.0f, steel);
            Box(safe, "Cuerpo (techo)", 0f, 0f, 0.97f, 0.84f, 0.7f, 0.06f, steel);
            Box(safe, "Cuerpo (piso)", 0f, 0f, 0.05f, 0.84f, 0.7f, 0.1f, steel);
            var money = new GameObject("Contenido").transform;
            money.SetParent(safe, false);
            for (int i = 0; i < 6; i++)
            {
                Box(money, "Fajo", -0.2f + (i % 3) * 0.2f, 0.05f, 0.15f + (i / 3) * 0.08f, 0.16f, 0.3f, 0.07f,
                    m.Plain("Billetes", new Color(0.35f, 0.55f, 0.4f)));
            }
            Transform door = Group(safe, "Puerta (bisagra)", -0.42f, -0.36f, 0f);
            Box(door, "Puerta", 0.42f, -0.04f, 0.5f, 0.84f, 0.08f, 1.0f, steel);
            Box(door, "Perilla", 0.42f, -0.1f, 0.62f, 0.12f, 0.04f, 0.12f, m.City("Ciudad_Aluminio"));
            Box(door, "Cerradura", 0.62f, -0.1f, 0.45f, 0.05f, 0.03f, 0.08f, m.City("Ciudad_Plastico_Negro"));
            Dynamic(safe);
            Fixture(site, "caja-fuerte", HeistSpotKind.Safe, 3.0f, 12.3f,
                View(door, Vector3.zero, new Vector3(0f, 105f, 0f), null, money.gameObject));

            // Escritorio del encargado y cajas de mercadería
            Material desk = m.Tiled("Ciudad_Madera_Marron", 1f, 1.4f, 0.8f);
            Box(root, "Escritorio", 5.3f, 13.1f, 0.75f, 1.4f, 0.7f, 0.05f, desk);
            Box(root, "Escritorio (pata)", 4.65f, 13.1f, 0.37f, 0.06f, 0.66f, 0.74f, desk);
            Box(root, "Escritorio (pata)", 5.95f, 13.1f, 0.37f, 0.06f, 0.66f, 0.74f, desk);
            Box(root, "Monitor", 5.3f, 13.25f, 0.98f, 0.5f, 0.06f, 0.36f, m.City("Ciudad_Plastico_Negro"));
            Material cardboard = m.Plain("Cartón", new Color(0.55f, 0.4f, 0.24f), 0.1f);
            var random = new System.Random(3);
            for (int i = 0; i < 7; i++)
            {
                float x = 5.6f + (i % 3) * 0.45f;
                float y = 8.8f + (i % 2) * 0.5f;
                float z = 0.2f + (i / 3) * 0.4f;
                Box(root, "Caja de mercadería", x, y, z, 0.42f + (float)random.NextDouble() * 0.04f, 0.46f, 0.38f, cardboard);
            }
            Shelves(root, "Estante del depósito", new Vector3(3.4f, 8.45f, 0f), 2.6f, 0.4f, 0f, 9);
        }

        private static FixtureView BuildServiceDoor(ShopSite site)
        {
            // La hoja gira hacia adentro del depósito.
            Transform hinge = Group(root, "Puerta de servicio (bisagra)", 7.1f, 10.6f, 0f);
            GameObject leaf = Box(hinge, "Puerta de servicio", 0f, 0.5f, 1.1f, 0.06f, 1.0f, 2.2f,
                m.Plain("Chapa de la puerta", new Color(0.18f, 0.26f, 0.24f), 0.4f));
            Box(hinge, "Refuerzo", 0f, 0.5f, 0.55f, 0.08f, 0.9f, 0.06f, m.City("Ciudad_Metal"));
            Box(hinge, "Refuerzo", 0f, 0.5f, 1.65f, 0.08f, 0.9f, 0.06f, m.City("Ciudad_Metal"));
            Box(hinge, "Manija", -0.06f, 0.88f, 1.05f, 0.04f, 0.04f, 0.18f, m.City("Ciudad_Aluminio"));
            Box(hinge, "Manija", 0.06f, 0.88f, 1.05f, 0.04f, 0.04f, 0.18f, m.City("Ciudad_Aluminio"));
            Dynamic(hinge);
            var view = hinge.gameObject.AddComponent<FixtureView>();
            view.Moving = hinge;
            view.OpenEuler = new Vector3(0f, -95f, 0f);
            view.Blocker = leaf.GetComponent<Collider>();
            return view;
        }

        private static void BuildPanel(Parts parts, ShopSite site)
        {
            Transform panel = Group(root, "Panel de alarma", 6.5f, -0.06f, 1.5f);
            Box(panel, "Caja", 0f, 0f, 0f, 0.34f, 0.1f, 0.44f, m.City("Ciudad_Plastico_Negro"));
            Box(panel, "Teclado", 0f, -0.055f, -0.07f, 0.22f, 0.012f, 0.18f, m.City("Ciudad_Plastico_Blanco"));
            GameObject lamp = Box(panel, "Luz", 0f, -0.055f, 0.13f, 0.08f, 0.02f, 0.08f, m.Emissive("Luz del panel", Color.green, 1f));
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            var light = new GameObject("Resplandor").AddComponent<Light>();
            light.transform.SetParent(panel, false);
            light.transform.localPosition = new Vector3(0f, 0.14f, -0.2f);
            light.type = LightType.Point;
            light.range = 1.5f;
            light.color = Color.green;
            light.intensity = 0.3f;
            light.shadows = LightShadows.None;
            Dynamic(panel);
            parts.PanelLamp = lamp.GetComponent<Renderer>();
            parts.PanelLight = light;
        }

        private static void BuildLights()
        {
            foreach ((string name, float y) in new[] { ("salón", 4.2f), ("depósito", 11.0f) })
            {
                Box(root, "Tubo del " + name, 3.6f, y, Height - 0.04f, 1.6f, 0.25f, 0.05f, m.Emissive("Tubo", new Color(1f, 0.97f, 0.9f), 3f));
                var lamp = new GameObject("Luz del " + name).AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = Local(3.6f, y, Height - 0.35f);
                lamp.type = LightType.Point;
                lamp.range = 9f;
                lamp.intensity = 3.5f;
                lamp.color = new Color(1f, 0.96f, 0.88f);
                lamp.shadows = LightShadows.Soft;
            }
        }

        // ------------------------------------------------------------------ personas

        private static void BuildPeople(Parts parts, ShopSite site, GameObject characterPrefab, SimulationRunner runner)
        {
            var hands = new List<HandsUpPose>();
            (string name, float x, float y, float yaw, int room, bool key, Color tint)[] employees =
            {
                ("Cajero", 2.7f, 6.3f, 180f, 0, false, new Color(1.25f, 0.85f, 0.62f)),
                ("Encargado", 5.3f, 12.3f, 180f, 1, true, new Color(0.62f, 0.68f, 0.78f)),
            };
            foreach (var e in employees)
            {
                Transform spot = Point(site, "Lugar del " + e.name.ToLowerInvariant(), e.x, e.y, 0f, e.yaw);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
                model.name = e.name;
                model.transform.SetPositionAndRotation(spot.position, spot.rotation);
                Dress(model, m.Tinted("Ropa_" + e.name, e.tint));
                var pose = model.AddComponent<HandsUpPose>();
                Wire(pose, ("animator", model.GetComponentInChildren<Animator>()));
                hands.Add(pose);
                site.Employees.Add(new ShopSite.Person { Spot = spot, Room = e.room, Flag = e.key });
            }
            parts.EmployeeHands = hands.ToArray();

            var customers = new List<NpcCharacter>();
            var customerHands = new List<HandsUpPose>();
            (string name, float x, float y, float yaw, bool flees, Color tint)[] people =
            {
                ("Clienta", 3.0f, 3.7f, 0f, false, new Color(0.7f, 1.15f, 0.75f)),
                ("Cliente", 5.5f, 2.4f, 90f, true, new Color(1.2f, 1.1f, 0.55f)),
            };
            foreach (var c in people)
            {
                Transform spot = Point(site, "Lugar de " + c.name.ToLowerInvariant(), c.x, c.y, 0f, c.yaw);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
                model.name = c.name;
                model.transform.SetPositionAndRotation(spot.position, spot.rotation);
                Dress(model, m.Tinted("Ropa_" + c.name, c.tint));
                var npc = model.AddComponent<NpcCharacter>();
                var driver = model.AddComponent<CharacterAnimatorDriver>();
                var pose = model.AddComponent<HandsUpPose>();
                Animator animator = model.GetComponentInChildren<Animator>();
                Wire(npc, ("runner", runner));
                Wire(driver, ("character", npc), ("animator", animator));
                Wire(pose, ("animator", animator));
                customers.Add(npc);
                customerHands.Add(pose);
                site.Customers.Add(new ShopSite.Person { Spot = spot, Room = 0, Flag = c.flees });
            }
            parts.Customers = customers.ToArray();
            parts.CustomerHands = customerHands.ToArray();
        }

        private static void Dress(GameObject model, Material clothes)
        {
            foreach (SkinnedMeshRenderer skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
            }
        }

        // ------------------------------------------------------------------ piezas

        private static void Fixture(ShopSite site, string id, HeistSpotKind kind, float x, float y, FixtureView view)
        {
            site.Fixtures.Add(new ShopSite.Fixture { Id = id, Kind = kind, Stand = Point(site, "Usar " + id, x, y), View = view });
        }

        private static void Pane(Transform parent, string name, float x, float y, float z, float sx, float sy, float sz,
            Material material)
        {
            GameObject pane = Box(parent, name, x, y, z, sx, sy, sz, material);
            Object.DestroyImmediate(pane.GetComponent<Collider>());
        }

        private static FixtureView View(Transform moving, Vector3 offset, Vector3 euler, GameObject glass, GameObject contents)
        {
            var view = moving.gameObject.AddComponent<FixtureView>();
            view.Moving = moving;
            view.OpenOffset = offset;
            view.OpenEuler = euler;
            view.Glass = glass;
            view.Contents = contents;
            return view;
        }

        private static void Shelves(Transform parent, string name, Vector3 basePoint, float width, float depth, float yaw, int seed)
        {
            Transform unit = Group(parent, name, basePoint.x, basePoint.y, basePoint.z);
            unit.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Material wood = m.Tiled("Ciudad_Madera_Blanca", 1f, width, 2.2f);
            Box(unit, "Fondo", 0f, -depth / 2f + 0.02f, 1.1f, width, 0.04f, 2.2f, wood);
            for (int level = 0; level < 4; level++)
            {
                float z = 0.3f + level * 0.5f;
                Box(unit, "Tabla", 0f, 0f, z, width, depth, 0.03f, wood);
                Products(unit, new Vector3(0f, 0.02f, z + 0.015f), width - 0.2f, depth * 0.7f, 0.12f, seed * 10 + level);
            }
        }

        /// <summary>Fila de productos de colores (sin marcas) sobre una tabla.</summary>
        private static void Products(Transform parent, Vector3 basePoint, float width, float depth, float minHeight, int seed)
        {
            Color[] colors =
            {
                new Color(0.8f, 0.15f, 0.1f), new Color(0.95f, 0.75f, 0.1f), new Color(0.1f, 0.35f, 0.7f),
                new Color(0.15f, 0.55f, 0.2f), new Color(0.9f, 0.45f, 0.1f), new Color(0.55f, 0.2f, 0.5f),
                new Color(0.9f, 0.9f, 0.85f),
            };
            var random = new System.Random(seed);
            for (float u = -width / 2f; u < width / 2f - 0.08f;)
            {
                float w = 0.07f + (float)random.NextDouble() * 0.12f;
                float h = minHeight + (float)random.NextDouble() * 0.18f;
                int c = random.Next(colors.Length);
                Material product = m.Plain("Producto " + c, colors[c]);
                GameObject item = Box(parent, "Producto", basePoint.x + u + w / 2f, basePoint.y, basePoint.z + h / 2f,
                    w * 0.9f, depth, h, product);
                Object.DestroyImmediate(item.GetComponent<Collider>());
                u += w + 0.01f;
            }
        }

        /// <summary>Punto del local: X a lo largo del frente, Y hacia adentro, Z arriba (en metros).</summary>
        private static Vector3 Local(float x, float y, float z) => new Vector3(x, z, y);

        private static Transform Group(Transform parent, string name, float x, float y, float z)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = Local(x, y, z);
            return group;
        }

        /// <summary>Cubo con centro (x, y, z) y medidas (ancho en X, fondo en Y, alto en Z), en ejes del local.</summary>
        private static GameObject Box(Transform parent, string name, float x, float y, float z, float sx, float sy, float sz,
            Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = Local(x, y, z);
            box.transform.localScale = Local(sx, sy, sz);
            box.GetComponent<Renderer>().sharedMaterial = material;
            box.isStatic = true;
            return box;
        }

        private static void Dynamic(Transform group)
        {
            foreach (Transform part in group.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
        }

        private static Transform Point(ShopSite site, string name, float x, float y, float z = 0f, float yaw = 0f)
        {
            var mark = new GameObject(name).transform;
            mark.SetParent(site.transform, false);
            mark.localPosition = Local(x, y, z);
            // yaw en grados: 0 = mirando hacia adentro del local, 180 = hacia la calle, 90 = a lo largo del frente
            mark.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return mark;
        }

        private static Transform Mark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] El barrio no tiene la marca " + name);
        }

        private static void Wire(Object target, params (string field, Object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(field)
                    ?? throw new System.InvalidOperationException($"[Litoral] {target.GetType().Name} no tiene el campo {field}");
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
