namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Rareza de un objeto (color en la grilla, en el mapa y en el códex). Son cinco, como en el género (A8, sesión 21):
    /// común gris, poco común verde, épico violeta, legendario dorado y exótico rojo. No hay "raro": el violeta que se
    /// llamaba así es el épico. Los números quedan fijos porque los guardan los datos; el 4 (el épico rosa de antes)
    /// ya no existe y los datos que lo tenían se pasaron al 2.
    /// </summary>
    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Epic = 2,
        Legendary = 3,
        Exotic = 5,
    }
}
