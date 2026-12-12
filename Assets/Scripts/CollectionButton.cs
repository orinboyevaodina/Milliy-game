using UnityEngine;
using UnityEngine.UI;

// Har qanday tugmaga qo'shilsa, bosilganda "Kolleksiya" sahifasini ochadi.
[RequireComponent(typeof(Button))]
public class CollectionButton : MonoBehaviour
{
    void Awake() { GetComponent<Button>().onClick.AddListener(CollectionWindow.Open); }
}
