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

        [Header("Fama por delitos (F3 parte E)")]
        [Tooltip("Puntos por abrir un mueble")] public float ContainerPoints;
        [Tooltip("Puntos por abrir una caja fuerte")] public float SafePoints;
        [Tooltip("Puntos por cortarle el arresto a otro ladrón")] public float CutPoints;

        [Header("Grupos y visita (F3 parte E)")]
        [Tooltip("Cuántos juegan juntos como mucho")] public int GroupMaxSize;
        [Tooltip("A cuántos metros se puede invitar a alguien")] public float InviteDistance;
        [Tooltip("Segundos que dura una invitación sin contestar")] public float InviteSeconds;
        [Tooltip("Minutos de visita a la Ciudad hasta el rastrillaje")] public float VisitMinutes;
        [Tooltip("Minutos antes del rastrillaje en que se avisa")] public float VisitWarnMinutes;

        [Tooltip("Versión de los datos (el generador completa lo que falta)")] public int Version;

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
            ContainerPoints = ContainerPoints,
            SafePoints = SafePoints,
            CutPoints = CutPoints,
        };

        public Litoral.Simulation.Groups.CrewTuning ToCrewTuning() => new Litoral.Simulation.Groups.CrewTuning
        {
            MaxSize = GroupMaxSize,
            InviteDistance = InviteDistance,
            InviteSeconds = InviteSeconds,
            VisitSeconds = VisitMinutes * 60f,
            VisitWarnSeconds = VisitWarnMinutes * 60f,
        };
    }
}
