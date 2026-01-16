using Firebase;
using Firebase.Firestore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ModuleAccessManager : MonoBehaviour
{
    public static event Action OnProgressUpdated;

    [Header("Modules")]
    public ModuleInfo[] modules;

    [Header("Visuals")]
    public Material lockedMaterial;
    public Material defaultMaterial;

    private FirebaseFirestore db;
    private string studentId;
    private int studentGrade;

    public bool IsInitialized { get; private set; } = false;

    // ?? Main entry point — everything initializes here now
    async void Start()
    {
        // --- Firebase Setup ---
        var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
        if (dependencyStatus != DependencyStatus.Available)
        {
            Debug.LogError($"? Could not resolve Firebase dependencies: {dependencyStatus}");
            return;
        }

        db = FirebaseFirestore.DefaultInstance;
        Debug.Log("? Firestore initialized!");

        // --- Session Data ---
        studentId = SessionManager.StudentId;
        if (string.IsNullOrEmpty(studentId))
        {
            Debug.LogError("? No StudentId in SessionManager");
            return;
        }

        // --- Load & Initialize ---
        await LoadStudentGrade();
        await InitializeModuleRecords();
        SetupModules();

        IsInitialized = true;
        Debug.Log("? ModuleAccessManager initialized successfully.");
    }

    // ?? Load the student's grade from Firestore
    private async Task LoadStudentGrade()
    {
        try
        {
            var docRef = db.Collection("students").Document(studentId);
            var doc = await docRef.GetSnapshotAsync();

            if (doc.Exists && doc.ContainsField("grade_level"))
            {
                string gradeValue = doc.GetValue<object>("grade_level").ToString()
                    .Replace("Grade", "").Trim();

                studentGrade = int.TryParse(gradeValue, out int parsedGrade) ? parsedGrade : 4;
                Debug.Log($"? Loaded Student Grade: Grade {studentGrade}");
            }
            else
            {
                Debug.LogWarning($"?? No student record found for {studentId}. Creating default Grade 4 record...");

                await docRef.SetAsync(new Dictionary<string, object>
                {
                    { "grade_level", "Grade 4" }
                });

                studentGrade = 4;
            }

            SessionManager.Grade = $"Grade {studentGrade}";
        }
        catch (Exception e)
        {
            Debug.LogError($"? LoadStudentGrade error: {e}");
            studentGrade = 4;
        }
    }

    // ?? Create module records in Firestore if they don't exist
    private async Task InitializeModuleRecords()
    {
        if (modules == null || modules.Length == 0)
        {
            Debug.LogWarning("?? No modules assigned in ModuleAccessManager!");
            return;
        }

        foreach (var m in modules)
        {
            if (m == null || string.IsNullOrEmpty(m.moduleName))
            {
                Debug.LogWarning("?? Skipping null or unnamed module.");
                continue;
            }

            string docName = m.moduleName.Trim();

            var moduleDoc = db
                .Collection("module_progress")
                .Document(studentId)
                .Collection("modules")
                .Document(docName);

            var snap = await moduleDoc.GetSnapshotAsync();

            if (!snap.Exists)
            {
                await moduleDoc.SetAsync(new Dictionary<string, object>
                {
                    { "completed", false },
                    { "grade_level", m.requiredGrade.ToString() }
                });

                Debug.Log($"?? Created new module record: {docName}");
            }
            else
            {
                if (snap.ContainsField("grade_level"))
                {
                    object gradeObj = snap.GetValue<object>("grade_level");
                    string gradeStr = gradeObj.ToString().Replace("Grade", "").Trim();

                    if (int.TryParse(gradeStr, out int parsedGrade))
                        m.requiredGrade = parsedGrade;
                    else
                        m.requiredGrade = 4;

                    Debug.Log($"?? Loaded required grade for {docName}: {m.requiredGrade}");
                }
            }
        }
    }

    // ?? Save module progress when completed
    public async Task SaveModuleProgress(string moduleName, string gradeLevel)
    {
        try
        {
            string studentId = SessionManager.StudentId;
            if (string.IsNullOrEmpty(studentId))
            {
                Debug.LogError("? Cannot save progress: No Student ID in session.");
                return;
            }

            string normalizedModule = moduleName.Trim();
            string normalizedGrade = gradeLevel.Replace("Grade", "").Trim();

            var docRef = db.Collection("module_progress")
                           .Document(studentId)
                           .Collection("modules")
                           .Document(normalizedModule);

            Dictionary<string, object> updateData = new Dictionary<string, object>
            {
                { "completed", true },
                { "timestamp", Timestamp.GetCurrentTimestamp() },
                { "grade_level", normalizedGrade }
            };

            await docRef.SetAsync(updateData, SetOptions.MergeAll);
            Debug.Log($"? Module '{normalizedModule}' marked complete for Grade {normalizedGrade}");

            OnProgressUpdated?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"? Failed to save module progress for '{moduleName}': {e.Message}");
        }
    }

    // ?? Check if a module has been completed
    public async Task<bool> IsModuleCompletedAsync(string moduleName)
    {
        try
        {
            string normalizedModule = moduleName.Trim();

            var docRef = db.Collection("module_progress")
                .Document(studentId)
                .Collection("modules")
                .Document(normalizedModule);

            var snap = await docRef.GetSnapshotAsync();

            if (snap.Exists && snap.ContainsField("completed"))
            {
                bool completed = snap.GetValue<bool>("completed");
                Debug.Log($"? {normalizedModule} completed: {completed}");
                return completed;
            }
            else
            {
                Debug.Log($"?? No module data found for: {normalizedModule}");
                return false;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"IsModuleCompletedAsync error: {e}");
            return false;
        }
    }

    // ?? Setup UI for modules (buttons, locks, visuals)
    private void SetupModules()
    {
        foreach (var m in modules)
        {
            if (m == null || m.moduleButton == null)
            {
                Debug.LogWarning($"?? Module '{m?.moduleName}' missing button reference!");
                continue;
            }

            bool unlocked = studentGrade >= m.requiredGrade;
            Debug.Log($"?? {m.moduleName} | Required: {m.requiredGrade} | Student: {studentGrade} | Unlocked: {unlocked}");

            m.moduleButton.interactable = unlocked;

            var img = m.moduleButton.GetComponent<Image>();
            if (img != null)
                img.color = unlocked ? Color.white : new Color(0.7f, 0.7f, 0.7f);

            m.moduleButton.onClick.RemoveAllListeners();

            if (unlocked)
            {
                string scene = m.sceneName;
                m.moduleButton.onClick.AddListener(() => SceneManager.LoadScene(scene));
            }
            else
            {
                m.moduleButton.onClick.AddListener(() =>
                    Debug.Log($"?? {m.moduleName} locked (Requires Grade {m.requiredGrade})"));
            }
        }
    }
}
