using Litoral.Simulation.Fame;
using UnityEngine;

namespace Litoral.Client.Fame
{
    /// <summary>Datos de diseño de la fama (asset editable en Assets/Litoral/Data/Fama). Los arreglos van del nivel 1 al 5.</summary>
    [CreateAssetMenu(menuName = "Litoral/Fama", fileName = "Fama")]
    public sealed class FameSettings : ScriptableObject
    {
        [Tooltip("Puntos para llegar a cada nivel (el primero es 0)")] public float[] PointsForLevel = new float[FameTuning.MaxLevel];
        [Tooltip("Puntos por segundo siendo ladrón en la Ciudad")] public float PointsPerSecond;
        [Tooltip("Puntos por escaparse de un golpe con algo encima")] public float EscapeBonus;
        [Tooltip("Nivel de arranque del que juega solo")] [Range(1, FameTuning.MaxLevel)] public int SoloStartLevel;
        [Tooltip("Nivel de arranque de una pareja")] [Range(1, FameTuning.MaxLevel)] public int PairStartLevel;
        [Tooltip("Nivel de arranque del grupo de 3")] [Range(1, FameTuning.MaxLevel)] public int GroupStartLevel;
        [Tooltip("Lo que el reducidor paga de más, por nivel (1 = igual)")] public float[] PriceFactor = new float[FameTuning.MaxLevel];
        [Tooltip("Lo que el contrabandista paga de más por la carga, por nivel (1 = igual)")] public float[] CargoPriceFactor = new float[FameTuning.MaxLevel];
        [Tooltip("Chance de un objeto extra al abrir un mueble, por nivel (0 a 1)")] public float[] ExtraLootChance = new float[FameTuning.MaxLevel];
        [Tooltip("Multiplica lo que tarda el aviso por radio a la policía, por nivel (menos = antes)")] public float[] PoliceResponseFactor = new float[FameTuning.MaxLevel];

        public FameTuning ToTuning() => new FameTuning
        {
            PointsForLevel = (float[])PointsForLevel.Clone(),
            PointsPerSecond = PointsPerSecond,
            EscapeBonus = EscapeBonus,
            SoloStartLevel = SoloStartLevel,
            PairStartLevel = PairStartLevel,
            GroupStartLevel = GroupStartLevel,
            CargoPriceFactor = (float[])CargoPriceFactor.Clone(),
            PriceFactor = (float[])PriceFactor.Clone(),
            ExtraLootChance = (float[])ExtraLootChance.Clone(),
            PoliceResponseFactor = (float[])PoliceResponseFactor.Clone(),
        };
    }
}
