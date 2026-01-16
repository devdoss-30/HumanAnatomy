using System.Collections;
using UnityEngine;
using System.Threading.Tasks;

public class ModuleCompletion : MonoBehaviour
{
    [Header("Module Settings")]
    public string moduleName;
    public float completionTime = 5f; // for testing

    [Header("Student Info")]
    public string gradeLevel;

    private ModuleAccessManager accessManager;
    private Coroutine completionTimer;
    private bool alreadyCompleted = false;

    private async void Start()
    {
        Debug.Log($"?? ModuleCompletion started for: {moduleName}");

        if (string.IsNullOrEmpty(gradeLevel))
        {
            if (!string.IsNullOrEmpty(SessionManager.Grade))
                gradeLevel = SessionManager.Grade.Replace("Grade", "").Trim();
            else
                gradeLevel = "4";
        }

        while (accessManager == null)
        {
            accessManager = FindAnyObjectByType<ModuleAccessManager>();
            await Task.Delay(200);
        }

        while (!accessManager.IsInitialized)
            await Task.Delay(200);

        moduleName = moduleName.Trim().ToLowerInvariant();

        bool completed = await accessManager.IsModuleCompletedAsync(moduleName);
        if (completed)
        {
            alreadyCompleted = true;
            Debug.Log($"? {moduleName} already completed — skipping timer.");
            return;
        }

        Debug.Log($"? Starting completion timer ({completionTime}s) for {moduleName}");
        completionTimer = StartCoroutine(CompletionCountdown());
    }

    private IEnumerator CompletionCountdown()
    {
        yield return new WaitForSeconds(completionTime);

        if (!alreadyCompleted)
            CompleteModule();
    }

    private async void CompleteModule()
    {
        try
        {
            await accessManager.SaveModuleProgress(moduleName, gradeLevel);
            alreadyCompleted = true;
            Debug.Log($"?? Module '{moduleName}' completed! (Grade {gradeLevel})");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"? Failed to complete module '{moduleName}': {e.Message}");
        }
    }

    private void OnDisable()
    {
        if (completionTimer != null)
            StopCoroutine(completionTimer);
    }
}
