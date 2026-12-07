using System.Collections.Generic;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Mathematics;

namespace Litoral.Simulation.Heists
{
    /// <summary>Dónde está cada cosa de un local que se puede robar (lo arma la escena con sus marcas).</summary>
    public sealed class ShopLayout
    {
        public readonly List<ShopRoom> Rooms = new List<ShopRoom>();
        /// <summary>En la vereda, frente a la puerta de adelante.</summary>
        public Vec3 FrontDoorOutside;
        /// <summary>Adentro, frente a la puerta de adelante.</summary>
        public Vec3 FrontDoorInside;
        /// <summary>Dónde se para el ladrón para usar la puerta de servicio desde afuera y desde adentro.</summary>
        public Vec3 ServiceDoorOutside;
        public Vec3 ServiceDoorInside;
        /// <summary>Dónde se para el ladrón para usar el panel de alarma (en la pared de afuera).</summary>
        public Vec3 Panel;
        /// <summary>Hasta dónde corre el cliente que sale a avisar.</summary>
        public Vec3 FleePoint;
        /// <summary>Por dónde llega la policía.</summary>
        public Vec3 PoliceSpawn;
        public readonly List<FixtureSpec> Fixtures = new List<FixtureSpec>();
        public readonly List<EmployeeSpec> Employees = new List<EmployeeSpec>();
        public readonly List<CustomerSpec> Customers = new List<CustomerSpec>();
        /// <summary>Objetos extra que pueden aparecer al abrir un mueble (según la fama).</summary>
        public readonly List<LootItem> BonusItems = new List<LootItem>();

        /// <summary>Índice del ambiente donde está el punto, o -1 si está afuera.</summary>
        public int RoomOf(Vec3 p)
        {
            for (int i = 0; i < Rooms.Count; i++)
            {
                if (Rooms[i].Contains(p)) return i;
            }
            return -1;
        }

        public bool IsInside(Vec3 p) => RoomOf(p) >= 0;
    }
}
