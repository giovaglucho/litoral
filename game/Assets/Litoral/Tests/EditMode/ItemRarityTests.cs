using System;
using Litoral.Simulation.Inventory;
using NUnit.Framework;

namespace Litoral.Simulation.Tests
{
    /// <summary>Rarezas y botín según el género (A8–A9, sesión 21).</summary>
    public sealed class ItemRarityTests
    {
        [Test]
        public void HayCincoRarezasConLosNumerosQueGuardanLosDatos()
        {
            Assert.AreEqual(5, Enum.GetValues(typeof(ItemRarity)).Length, "común, poco común, épico, legendario, exótico");
            Assert.AreEqual(0, (int)ItemRarity.Common);
            Assert.AreEqual(1, (int)ItemRarity.Uncommon);
            Assert.AreEqual(2, (int)ItemRarity.Epic, "el violeta que se llamaba raro");
            Assert.AreEqual(3, (int)ItemRarity.Legendary);
            Assert.AreEqual(5, (int)ItemRarity.Exotic);
            Assert.IsFalse(Enum.IsDefined(typeof(ItemRarity), 4), "el épico rosa ya no existe");
        }

        [Test]
        public void CincoLingotesEntranEnUnaPilaDeDosCasillas()
        {
            var grid = new GridInventory(5, 3);
            var lingote = new LootItem("Lingote de oro", 52000, 2, 1, ItemRarity.Legendary, 5);
            Assert.AreEqual(6, grid.Add(lingote, 6));
            Assert.AreEqual(2, grid.Count, "una pila de 5 y otra de 1");
            Assert.AreEqual(4, grid.UsedCells);
        }
    }
}
