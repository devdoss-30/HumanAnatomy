using System.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;

public static class ModuleProgressHelper
{
    /// <summary>
    /// Marks a module as completed in Firestore under:
    /// /module_progress/{studentId}/modules/{moduleName}
    /// </summary>
    public static async Task MarkModuleCompleted(string moduleName, int gradeLevel = 4)
    {
        string studentId = SessionManager.StudentId;

        if (string.IsNullOrEmpty(studentId))
        {
            Debug.LogError("ModuleProgressHelper: No StudentId in SessionManager");
            return;
        }

        try
        {
            var db = FirebaseFirestore.DefaultInstance;
            var docRef = db
                .Collection("module_progress")
                .Document(studentId)
                .Collection("modules")
                .Document(moduleName);

            await docRef.SetAsync(new
            {
                completed = true,
                grade_level = gradeLevel,
                lastUpdated = Timestamp.GetCurrentTimestamp()
            }, SetOptions.MergeAll);

            Debug.Log($"? ModuleProgressHelper: Marked '{moduleName}' completed for {studentId}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"? ModuleProgressHelper: Failed to mark '{moduleName}' complete: {e.Message}");
        }
    }
}
