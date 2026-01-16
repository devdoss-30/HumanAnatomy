using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ModuleInfo
{
    public string moduleName;    // document ID in student's modules subcollection
    public int requiredGrade;    // grade for this module
    public string sceneName;     // scene to load when completed / clicked
    public Button moduleButton;  // assign the button in Inspector
}
