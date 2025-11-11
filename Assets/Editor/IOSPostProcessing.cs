#if UNITY_IOS
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using UnityEngine;
 
public class IOSPostProcessing: IPostprocessBuildWithReport
{
    public int callbackOrder => 0;
     
    public void OnPostprocessBuild(BuildReport report)
    {
        //Fixme: not needed as this IS iOS
        if (report.summary.platform != BuildTarget.iOS)
            return;
 
        var projectPath = report.summary.outputPath + "/Unity-iPhone.xcodeproj/project.pbxproj";
 
        var pbxProject = new PBXProject();
        pbxProject.ReadFromFile(projectPath);
 
        //Main Target
        var target = pbxProject.GetUnityMainTargetGuid();
        pbxProject.SetBuildProperty(target, "ENABLE_BITCODE", "NO");
         
        //Unity Tests
        target = pbxProject.TargetGuidByName(PBXProject.GetUnityTestTargetName());
        pbxProject.SetBuildProperty(target, "ENABLE_BITCODE", "NO");
         
        //Unity Framework
        target = pbxProject.GetUnityFrameworkTargetGuid();
        pbxProject.SetBuildProperty(target, "ENABLE_BITCODE", "NO");
         
        pbxProject.WriteToFile(projectPath);
    }
}

#endif
 