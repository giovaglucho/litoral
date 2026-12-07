using UnityEngine;
using UnityEngine.SceneManagement;

namespace Litoral.Client.Robo
{
    /// <summary>
    /// Elige la escena: F1 robo, F2 esquina (arte y FPS), F3 pista de movimiento, F4 barrio de prueba.
    /// Desde la línea de comandos: -benchmark va a la esquina y -demo a la pista.
    /// </summary>
    public sealed class SceneRouter : MonoBehaviour
    {
        public const string RobberyScene = "PruebaRobo";
        public const string ArtScene = "PruebaArte";
        public const string MovementScene = "PruebaMovimiento";
        public const string NeighborhoodScene = "Barrio";

        private static SceneRouter instance;

        private void Awake()
        {
            if (instance != null)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            if (CommandLine.Has("-benchmark")) SceneManager.LoadScene(ArtScene);
            else if (CommandLine.Has("-demo")) SceneManager.LoadScene(MovementScene);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) SceneManager.LoadScene(RobberyScene);
            if (Input.GetKeyDown(KeyCode.F2)) SceneManager.LoadScene(ArtScene);
            if (Input.GetKeyDown(KeyCode.F3)) SceneManager.LoadScene(MovementScene);
            if (Input.GetKeyDown(KeyCode.F4)) SceneManager.LoadScene(NeighborhoodScene);
        }
    }
}