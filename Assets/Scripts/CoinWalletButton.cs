using UnityEngine;
using UnityEngine.UI;

// Tanga paneli yoki tugmasiga qo'shiladi: bosilganda "Tangalarim" oynasi ochiladi.
[RequireComponent(typeof(Button))]
public class CoinWalletButton : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(CoinWallet.Open);
    }
}
