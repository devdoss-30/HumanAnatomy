using Firebase.Firestore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ChangePassword : MonoBehaviour
{
    [Header("UI Elements")]
    public TMP_InputField newPasswordInput;
    public TMP_InputField confirmPasswordInput;
    public TMP_Text statusText;
    public GameObject loadingPanel;

    [Header("Password Toggle UI (optional)")]
    public Image eyeIconNew;
    public Image eyeIconConfirm;
    public Sprite eyeOpen;
    public Sprite eyeClosed;

    [Header("Scene Settings")]
    public string loginScene = "LoginScene";
    public string userSettingsScene = "UserSettingsScene";

    private FirebaseFirestore db;
    private bool isNewPasswordVisible = false;
    private bool isConfirmPasswordVisible = false;
    private bool mustChangePassword = false;

    private void Start()
    {
        db = FirebaseFirestore.DefaultInstance;
        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        mustChangePassword = PlayerPrefs.GetInt("must_change_password", 0) == 1;
    }

    public void OnChangePasswordClicked()
    {
        string newPassword = newPasswordInput.text.Trim();
        string confirmPassword = confirmPasswordInput.text.Trim();

        if (string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
        {
            statusText.text = "Please fill out all fields.";
            return;
        }

        if (newPassword != confirmPassword)
        {
            statusText.text = "Passwords do not match.";
            return;
        }

        if (newPassword.Length < 6)
        {
            statusText.text = "Password must be at least 6 characters long.";
            return;
        }

        string studentCode = PlayerPrefs.GetString("student_code", "");
        if (string.IsNullOrEmpty(studentCode))
        {
            statusText.text = "Student not found. Please log in again.";
            return;
        }

        UpdatePassword(studentCode, newPassword);
    }

    private async void UpdatePassword(string studentCode, string newPass)
    {
        try
        {
            loadingPanel.SetActive(true);
            statusText.text = "Updating password...";

            byte[] saltBytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(saltBytes);
            }
            string saltB64 = Convert.ToBase64String(saltBytes);
            string hashB64 = ComputePBKDF2(newPass, saltB64, 100000);

            var query = db.Collection("students").WhereEqualTo("student_code", studentCode).Limit(1);
            var snapshot = await query.GetSnapshotAsync();

            var doc = snapshot.Documents.FirstOrDefault();
            if (doc == null)
            {
                loadingPanel.SetActive(false);
                statusText.text = "Student record not found.";
                return;
            }

            DocumentReference docRef = doc.Reference;
            var authData = new Dictionary<string, object>
            {
                { "hash_b64", hashB64 },
                { "salt_b64", saltB64 }
            };

            var updates = new Dictionary<string, object>
            {
                { "auth", authData },
                { "must_change_password", false }
            };

            await docRef.UpdateAsync(updates);

            loadingPanel.SetActive(false);
            statusText.text = "? Password updated successfully!";
            await Task.Delay(1200);

            // Decide next scene based on context
            if (mustChangePassword)
            {
                PlayerPrefs.SetInt("must_change_password", 0);
                PlayerPrefs.Save();
                SceneManager.LoadScene(loginScene);
            }
            else
            {
                SceneManager.LoadScene(userSettingsScene);
            }
        }
        catch (Exception ex)
        {
            loadingPanel.SetActive(false);
            statusText.text = "? Error updating password.";
            Debug.LogError(ex);
        }
    }

    private string ComputePBKDF2(string password, string saltB64, int iterations)
    {
        byte[] saltBytes = Convert.FromBase64String(saltB64);
        using (var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, iterations, HashAlgorithmName.SHA256))
        {
            byte[] hash = pbkdf2.GetBytes(32);
            return Convert.ToBase64String(hash);
        }
    }

    #region Password Toggle
    public void ToggleNewPasswordVisibility()
    {
        isNewPasswordVisible = !isNewPasswordVisible;
        newPasswordInput.contentType = isNewPasswordVisible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        newPasswordInput.ForceLabelUpdate();
        if (eyeIconNew != null) eyeIconNew.sprite = isNewPasswordVisible ? eyeOpen : eyeClosed;
    }

    public void ToggleConfirmPasswordVisibility()
    {
        isConfirmPasswordVisible = !isConfirmPasswordVisible;
        confirmPasswordInput.contentType = isConfirmPasswordVisible ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
        confirmPasswordInput.ForceLabelUpdate();
        if (eyeIconConfirm != null) eyeIconConfirm.sprite = isConfirmPasswordVisible ? eyeOpen : eyeClosed;
    }
    #endregion
}
