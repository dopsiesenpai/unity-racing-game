using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class RemoveTokyoCockpitOnce
{
    static RemoveTokyoCockpitOnce()=>EditorApplication.delayCall+=Remove;
    private static void Remove()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.playModeStateChanged+=Resume;return;}
        try
        {
            const string folder="Assets/Racing/Tokyo/RearLights";
            if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Racing/Tokyo","RearLights");
            foreach(string asset in new[]{"Brake Red.mat","Rear Strip Running.mat","Connecting Rear Light Bar.asset"})
            {
                string old="Assets/Racing/Tokyo/Cockpit/"+asset;
                if(AssetDatabase.LoadMainAssetAtPath(old))
                {
                    string error=AssetDatabase.MoveAsset(old,folder+"/"+asset);
                    if(!string.IsNullOrEmpty(error))throw new Exception(error);
                }
            }
            var scene=SceneManager.GetActiveScene();
            if(scene.path=="Assets/Scenes/TokyoNight.unity"&&!scene.isDirty&&SceneManager.sceneCount==1)
                EditorSceneManager.OpenScene(scene.path);
            AssetDatabase.DeleteAsset("Assets/Racing/Tokyo/Cockpit");
            AssetDatabase.DeleteAsset("Assets/Racing/Scripts/TokyoCockpitDashboard.cs");
            File.WriteAllText("Library/TokyoCockpitRemoved.txt","Cockpit assets removed. Rear lights retained. Two exterior camera modes.");
            EditorApplication.delayCall+=()=>AssetDatabase.DeleteAsset("Assets/Racing/Editor/RemoveTokyoCockpitOnce.cs");
        }catch(Exception e){File.WriteAllText("Library/TokyoCockpitRemoved.txt",e.ToString());}
    }
    private static void Resume(PlayModeStateChange change)
    {
        if(change!=PlayModeStateChange.EnteredEditMode)return;
        EditorApplication.playModeStateChanged-=Resume;EditorApplication.delayCall+=Remove;
    }
}
