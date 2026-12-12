using UnityEngine;
using UnityEngine.UI;

// Har qanday tugmaga qo'shilsa, bosilganda "Xarita" sahifasini ochadi.
[RequireComponent(typeof(Button))]
public class MapButton : MonoBehaviour
{
    void Awake() { GetComponent<Button>().onClick.AddListener(MapWindow.Open); }

    void Start()
    {
        if (!MapWindow.OpenOnStart) return;
        MapWindow.OpenOnStart = false;
        MapWindow.Open();
    }
}
