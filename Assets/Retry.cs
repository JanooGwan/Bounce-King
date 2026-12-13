using UnityEngine;
using UnityEngine.SceneManagement;

public class Retry : MonoBehaviour
{
    public Canvas myCanvas;

    // Legacy scene retries stay free even when the network is unavailable.
    public void ReplayGame() { SceneManager.LoadScene("InGame"); }
}
