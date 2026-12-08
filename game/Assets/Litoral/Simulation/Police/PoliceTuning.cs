namespace Litoral.Simulation.Police
{
    /// <summary>Números de la policía IA (vienen de los datos de diseño).</summary>
    public sealed class PoliceTuning
    {
        /// <summary>Patrullas a pie en la calle según el nivel de fama del ladrón (1 a 5).</summary>
        public int[] PatrolsByFame = { 1, 2, 2, 3, 3 };
        /// <summary>Hasta cuántos metros ve a un ladrón.</summary>
        public float ViewDistance;
        /// <summary>Medio ángulo del campo de visión (grados) mientras no persigue.</summary>
        public float ViewHalfAngle;
        /// <summary>Más cerca que esto lo nota aunque esté de espaldas.</summary>
        public float NoticeDistance;
        /// <summary>Cuánto tiempo lo tiene que ver una patrulla tranquila para salir a perseguirlo.</summary>
        public float NoticeSeconds;
        /// <summary>Agachado se lo ve desde menos lejos (factor de la distancia).</summary>
        public float CrouchViewFactor;
        public float EyeHeight;
        /// <summary>Sin verlo durante este tiempo, deja de perseguir y lo busca donde lo vio por última vez.</summary>
        public float LoseSightSeconds;
        /// <summary>Cuánto lo busca antes de volver a patrullar.</summary>
        public float SearchSeconds;
        public float ArrestDistance;
        public float ArrestSeconds;
        /// <summary>Lo que tarda el aviso por radio en llegar a la patrulla (antes de la fama).</summary>
        public float RadioDelaySeconds;
        /// <summary>Patrullas que están a menos de esto de una persecución se suman.</summary>
        public float BackupDistance;
        /// <summary>A esta distancia del lugar del aviso, la patrulla "llegó".</summary>
        public float ArrivalDistance;
        public float NodeReachedDistance = 2f;
        /// <summary>Velocidad de carrera de los policías (para estimar cuánto tardan).</summary>
        public float SprintSpeed;
        /// <summary>Si la patrulla persigue a cualquier ladrón que ve (true) o solo a quien tiene un golpe denunciado.</summary>
        public bool ChaseAnyRobber = true;
        /// <summary>Cuánto dura el cerco: un policía corta el Paso después de una denuncia (segundos).</summary>
        public float BlockadeSeconds = 180f;
    }
}
