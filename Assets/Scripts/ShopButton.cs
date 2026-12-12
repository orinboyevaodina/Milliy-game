using UnityEngine;
using UnityEngine.UI;

// Har qanday tugmaga qo'shilsa, bosilganda "Do'kon" oynasini ochadi.
[RequireComponent(typeof(Button))]
public class ShopButton : MonoBehaviour
{
    void Awake() { GetComponent<Button>().onClick.AddListener(ShopWindow.Open); }
}
