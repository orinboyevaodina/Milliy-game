using UnityEngine;
using UnityEngine.UI;

// Har qanday tugmaga qo'shilsa, bosilganda "Yutuqlar" oynasini ochadi.
[RequireComponent(typeof(Button))]
public class AchievementsButton : MonoBehaviour
{
    void Awake() { GetComponent<Button>().onClick.AddListener(AchievementsWindow.Open); }
}
