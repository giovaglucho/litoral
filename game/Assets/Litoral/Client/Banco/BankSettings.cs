using Litoral.Simulation.Banking;
using UnityEngine;

namespace Litoral.Client.Banking
{
    /// <summary>Datos de diseño del Banco Ribereño (asset editable en Assets/Litoral/Data/Banco).</summary>
    [CreateAssetMenu(menuName = "Litoral/Banco", fileName = "Banco")]
    public sealed class BankSettings : ScriptableObject
    {
        [Tooltip("m de la ventanilla o del cajero para usarlos")] public float InteractDistance;
        [Tooltip("m/s: más rápido que esto cancela el trámite o la extracción")] public float CancelSpeed;
        [Tooltip("$ en efectivo que hay que depositar para abrir la cuenta")] public int OpeningMinimum;
        [Tooltip("s que dura el trámite de abrir la cuenta")] public float OpenSeconds;
        [Tooltip("$ que da el cajero por extracción")] public int WithdrawAmount;
        [Tooltip("s que tarda el cajero")] public float WithdrawSeconds;

        public BankTuning ToTuning() => new BankTuning
        {
            InteractDistance = InteractDistance,
            CancelSpeed = CancelSpeed,
            OpeningMinimum = OpeningMinimum,
            OpenSeconds = OpenSeconds,
            WithdrawAmount = WithdrawAmount,
            WithdrawSeconds = WithdrawSeconds,
        };
    }
}
