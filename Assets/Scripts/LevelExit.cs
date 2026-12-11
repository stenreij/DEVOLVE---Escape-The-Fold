using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public sealed class LevelExit : MonoBehaviour
{
    private bool reached;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached || PaperTransition.IsBusy || !other.TryGetComponent(out PlayerForm _)) return;
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        reached = next < SceneManager.sceneCountInBuildSettings
            ? PaperTransition.LoadLevel(next, true)
            : PaperTransition.Finish(FindFirstObjectByType<LevelControls>());
    }
}
