using Litoral.Simulation.Banking;
using UnityEngine;

namespace Litoral.Client.Banking
{
    /// <summary>Datos de diseño del Banco Ribereño (asset editable en Assets/Litoral/Data/Banco).</summary>
    [CreateAssetMenu(menuName = "Litoral/Banco", fileName = "Banco")]
    public sealed class BankSettings : ScriptableObject
    {
        [Tooltip("m de la ventanilla o del cajero para usarlos")] public float InteractDistance;
        [Tooltip("m/s: más rápido que esto cancela la extracción")] public float CancelSpeed;
        [Tooltip("$ en efectivo que cuesta abrir la cuenta (se gasta, no pasa a la cuenta)")] public int OpeningCost;
        [Tooltip("s que el empleado espera la confirmación")] public float ConfirmSeconds;
        [Tooltip("$ que da el cajero por extracción")] public int WithdrawAmount;
        [Tooltip("s que tarda el cajero")] public float WithdrawSeconds;

        public BankTuning ToTuning() => new BankTuning
        {
            InteractDistance = InteractDistance,
            CancelSpeed = CancelSpeed,
            OpeningCost = OpeningCost,
            ConfirmSeconds = ConfirmSeconds,
            WithdrawAmount = WithdrawAmount,
            WithdrawSeconds = WithdrawSeconds,
        };
    }
}
