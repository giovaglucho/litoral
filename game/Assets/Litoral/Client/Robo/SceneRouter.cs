using UnityEngine;
using UnityEngine.SceneManagement;

namespace Litoral.Client.Robo
{
    /// <summary>
    /// Elige la escena al arrancar: el juego abre en el barrio; solo para medir, -benchmark va a la esquina de la prueba
    /// de arte (FPS) y -demo a la pista de movimiento. (La escena vieja del robo, con su policía, se borró al cerrar F2;
    /// las teclas F1–F4 que saltaban de escena, también.)
    /// </summary>
    public sealed class SceneRouter : MonoBehaviour
    {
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
    }
}