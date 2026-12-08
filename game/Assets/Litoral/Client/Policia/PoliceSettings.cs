using Litoral.Simulation.Fame;
using Litoral.Simulation.Police;
using UnityEngine;

namespace Litoral.Client.Police
{
    /// <summary>Datos de diseño de la policía IA (asset editable en Assets/Litoral/Data/Policia).</summary>
    [CreateAssetMenu(menuName = "Litoral/Policía", fileName = "Policia")]
    public sealed class PoliceSettings : ScriptableObject
    {
        [Header("Patrullas")]
        [Tooltip("Patrullas a pie en la calle según la fama del ladrón (niveles 1 a 5)")] public int[] PatrollersByFame = new int[FameTuning.MaxLevel];
        [Tooltip("Policías que hay en total (patrullas + refuerzos)")] public int Officers;
        [Tooltip("m/s corriendo")] public float SprintSpeed;

        [Header("Vista")]
        [Tooltip("m hasta donde ve a un ladrón")] public float ViewDistance;
        [Tooltip("grados: medio ángulo del campo de visión")] public float ViewHalfAngle;
        [Tooltip("m: más cerca lo nota aunque esté de espaldas")] public float NoticeDistance;
        [Tooltip("s que lo tiene que ver una patrulla tranquila para salir a perseguirlo")] public float NoticeSeconds;
        [Tooltip("agachado se lo ve desde menos lejos (factor)")] public float CrouchViewFactor;
        [Tooltip("m: altura de los ojos")] public float EyeHeight;
        [Tooltip("si persigue a cualquier ladrón que ve (si no, solo al de un golpe denunciado)")] public bool ChaseAnyRobber = true;

        [Header("Persecución y arresto")]
        [Tooltip("s sin verlo para pasar a buscarlo")] public float LoseSightSeconds;
        [Tooltip("s que lo busca antes de volver a patrullar")] public float SearchSeconds;
        [Tooltip("m: patrullas a menos de esto se suman a una persecución")] public float BackupDistance;
        [Tooltip("m")] public float ArrestDistance;
        [Tooltip("s de contacto para esposar")] public float ArrestSeconds;

        [Header("Avisos")]
        [Tooltip("s que tarda el aviso por radio (la fama lo acorta)")] public float RadioDelaySeconds;
        [Tooltip("m del lugar del aviso para dar por llegada a la patrulla")] public float ArrivalDistance;

        [Header("Cerco (GDD 3.0)")]
        [Tooltip("s que un policía corta el Paso después de una denuncia")] public float BlockadeSeconds = 180f;
        [Tooltip("dónde se para el del cerco: la entrada de la Ciudad al Puente")] public Vector3 BlockadePoint = new Vector3(398f, 0f, 401f);
        [Tooltip("esquina de la Avenida Costanera donde se sube al Puente")] public Vector3 BridgeFoot = new Vector3(372f, 0f, 401f);

        [Header("Calles (las pone el generador del barrio)")]
        [Tooltip("X de las calles que van de norte a sur")] public float[] StreetXs;
        [Tooltip("Z de las calles que van de este a oeste")] public float[] StreetZs;

        public PoliceTuning ToTuning() => new PoliceTuning
        {
            PatrolsByFame = (int[])PatrollersByFame.Clone(),
            ViewDistance = ViewDistance,
            ViewHalfAngle = ViewHalfAngle,
            NoticeDistance = NoticeDistance,
            NoticeSeconds = NoticeSeconds,
            CrouchViewFactor = CrouchViewFactor,
            EyeHeight = EyeHeight,
            LoseSightSeconds = LoseSightSeconds,
            SearchSeconds = SearchSeconds,
            ArrestDistance = ArrestDistance,
            ArrestSeconds = ArrestSeconds,
            RadioDelaySeconds = RadioDelaySeconds,
            BackupDistance = BackupDistance,
            ArrivalDistance = ArrivalDistance,
            SprintSpeed = SprintSpeed,
            ChaseAnyRobber = ChaseAnyRobber,
            BlockadeSeconds = BlockadeSeconds,
        };
    }
}
