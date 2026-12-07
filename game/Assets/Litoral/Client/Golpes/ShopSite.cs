using System;
using System.Collections.Generic;
using Litoral.Client.Characters;
using Litoral.Simulation.Heists;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>Marcas de la escena que dicen dónde está cada cosa de un local que se puede robar.</summary>
    public sealed class ShopSite : MonoBehaviour
    {
        [Serializable]
        public sealed class Room
        {
            public string Name;
            public Transform Min;
            public Transform Max;
        }

        [Serializable]
        public sealed class Fixture
        {
            public string Id;
            public HeistSpotKind Kind;
            /// <summary>Dónde se para el ladrón para usarlo.</summary>
            public Transform Stand;
            public FixtureView View;
        }

        [Serializable]
        public sealed class Person
        {
            public Transform Spot;
            public int Room;
            /// <summary>Empleado: tiene la llave de la caja fuerte. Cliente: sale corriendo.</summary>
            public bool Flag;
        }

        public string ShopName = "Kiosco";
        public List<Room> Rooms = new List<Room>();
        public Transform FrontDoorOutside;
        public Transform FrontDoorInside;
        public Transform ServiceDoorOutside;
        public Transform ServiceDoorInside;
        public Transform Panel;
        public Transform FleePoint;
        public Transform PoliceSpawn;
        public List<Fixture> Fixtures = new List<Fixture>();
        public List<Person> Employees = new List<Person>();
        public List<Person> Customers = new List<Person>();

        public ShopLayout ToLayout(HeistSettings settings)
        {
            var layout = new ShopLayout
            {
                FrontDoorOutside = FrontDoorOutside.position.ToSimulation(),
                FrontDoorInside = FrontDoorInside.position.ToSimulation(),
                ServiceDoorOutside = ServiceDoorOutside.position.ToSimulation(),
                ServiceDoorInside = ServiceDoorInside.position.ToSimulation(),
                Panel = Panel.position.ToSimulation(),
                FleePoint = FleePoint.position.ToSimulation(),
                PoliceSpawn = PoliceSpawn.position.ToSimulation(),
            };
            foreach (Room room in Rooms)
            {
                layout.Rooms.Add(new ShopRoom(room.Name, room.Min.position.ToSimulation(), room.Max.position.ToSimulation()));
            }
            foreach (Fixture fixture in Fixtures)
            {
                Vector2Int grid = settings.GridSizeFor(fixture.Id);
                layout.Fixtures.Add(new FixtureSpec
                {
                    Id = fixture.Id,
                    Kind = fixture.Kind,
                    Position = fixture.Stand.position.ToSimulation(),
                    Loot = settings.LootFor(fixture.Id),
                    GridWidth = grid.x,
                    GridHeight = grid.y,
                });
            }
            foreach (HeistSettings.ItemData item in settings.BonusItems)
            {
                layout.BonusItems.Add(new Simulation.Inventory.LootItem(item.Name, item.Value, item.Width, item.Height));
            }
            foreach (Person person in Employees)
            {
                layout.Employees.Add(new EmployeeSpec
                {
                    Position = person.Spot.position.ToSimulation(),
                    FacingYaw = person.Spot.eulerAngles.y,
                    Room = person.Room,
                    HasKey = person.Flag,
                });
            }
            foreach (Person person in Customers)
            {
                layout.Customers.Add(new CustomerSpec
                {
                    Position = person.Spot.position.ToSimulation(),
                    FacingYaw = person.Spot.eulerAngles.y,
                    Room = person.Room,
                    Flees = person.Flag,
                });
            }
            return layout;
        }
    }
}
