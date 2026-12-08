using Litoral.Simulation.Custody;
using UnityEngine;

namespace Litoral.Client.Custody
{
    /// <summary>Números de la rendición, el derribo y la reaparición (los genera CustodyDataBuilder).</summary>
    [CreateAssetMenu(menuName = "Litoral/Custodia")]
    public sealed class CustodySettings : ScriptableObject
    {
        [Tooltip("Vida llena")] public float MaxHealth = 100f;
        [Tooltip("Segundos manteniendo X, quieto, para levantar las manos")] public float SurrenderSeconds = 1f;
        [Tooltip("Segundos manteniendo X para bajarlas")] public float HandsDownSeconds = 1f;
        [Tooltip("m/s: moverse más rápido cancela la rendición a medio hacer")] public float CancelSpeed = 0.6f;
        [Tooltip("Segundos en el piso antes de caer (llega con las armas, H5)")] public float DownedSeconds = 30f;
        [Tooltip("Segundos manteniendo X en el piso para rendirse")] public float SurrenderFromDownSeconds = 1.5f;
        [Tooltip("Vida con la que se levanta un derribado")] public float ReviveHealth = 30f;
        [Tooltip("Segundos que se ve el parte antes de poder elegir")] public float ReportSeconds = 2.5f;
        [Tooltip("Segundos del paso a blanco y negro al empezar el parte (presentación)")] public float GrayFadeSeconds = 0.25f;
        [Tooltip("Cuenta regresiva para reaparecer")] public float RespawnSeconds = 5f;
        [Tooltip("Si no elige, a los cuántos segundos va solo al Parador")] public float AutoChooseSeconds = 12f;

        public CustodyTuning ToTuning() => new CustodyTuning
        {
            MaxHealth = MaxHealth,
            SurrenderSeconds = SurrenderSeconds,
            HandsDownSeconds = HandsDownSeconds,
            CancelSpeed = CancelSpeed,
            DownedSeconds = DownedSeconds,
            SurrenderFromDownSeconds = SurrenderFromDownSeconds,
            ReviveHealth = ReviveHealth,
            ReportSeconds = ReportSeconds,
            RespawnSeconds = RespawnSeconds,
            AutoChooseSeconds = AutoChooseSeconds,
        };
    }
}
