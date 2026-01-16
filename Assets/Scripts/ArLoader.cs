using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

public class EnsureARLoader : MonoBehaviour
{
    private IEnumerator Start()
    {
        var xrManager = XRGeneralSettings.Instance.Manager;

        if (xrManager == null)
        {
            Debug.LogError("XRGeneralSettings.Instance.Manager is null. Please check XR Plug-in Management settings.");
            yield break;
        }

        // Initialize loader if not yet active
        if (xrManager.activeLoader == null)
        {
            Debug.Log("Initializing AR Loader...");
            yield return xrManager.InitializeLoader();
        }

        // Start subsystems if loader was initialized
        if (xrManager.activeLoader != null)
        {
            xrManager.StartSubsystems();
            Debug.Log("? AR subsystems started successfully.");
        }
        else
        {
            Debug.LogError("? Failed to initialize AR Loader — No active loader found. Make sure ARCore is enabled under Project Settings > XR Plug-in Management > Android.");
        }
    }

    
}
