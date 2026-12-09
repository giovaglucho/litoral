using UnityEngine;

namespace Litoral.Client.Map
{
    /// <summary>
    /// Las calles del barrio de prueba (centro de cada una), para el GPS, el minimapa y el mapa grande. Antes vivían en los
    /// datos de la policía IA, que salió en F2. Asset editable en Assets/Litoral/Data/Calles.
    /// </summary>
    [CreateAssetMenu(menuName = "Litoral/Calles", fileName = "Calles")]
    public sealed class StreetSettings : ScriptableObject
    {
        [Tooltip("X de las calles que van de norte a sur")] public float[] StreetXs;
        [Tooltip("Z de las calles que van de este a oeste")] public float[] StreetZs;
    }
}
