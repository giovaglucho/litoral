namespace Litoral.Simulation.Inventory
{
    /// <summary>
    /// Rareza de un objeto (color en la grilla y en el mapa): común gris, poco común verde, raro violeta, legendario amarillo;
    /// épico rosa y exótico rojo (sesión 19, para las fichas grandes de la ruleta; van al final para no mover los datos guardados).
    /// </summary>
    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Legendary,
        Epic,
        Exotic,
    }
}
