using UnityEngine;
using TMPro;

public class UI_Stats : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI stats;
    [SerializeField] private CoreBeacon coreBeacon;

    private void Awake()
    {
        if (coreBeacon == null)
        {
            coreBeacon = FindObjectOfType<CoreBeacon>();
        }
    }

    void Update()
    {
        stats.text =
        "Energy Crystals: " + GameManager.Instance.GetEnergyCrystals() 
        + "\nBeacon Health: " + coreBeacon.getBeaconHealth();
    }
}

        