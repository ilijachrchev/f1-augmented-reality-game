#if UNITY_EDITOR_OSX
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
public static class IOSBuildPostprocessor
{
    private const string RoomPlanStubProjectPath = "Libraries/UnityARKitRoomPlanStubs.cpp";
    [PostProcessBuild(1000)]
    public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS)
        {
            return;
        }
        WriteRoomPlanStubs(pathToBuiltProject);
        PatchProject(pathToBuiltProject);
    }
    private static void WriteRoomPlanStubs(string pathToBuiltProject)
    {
        string filePath = Path.Combine(pathToBuiltProject, RoomPlanStubProjectPath);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath));
        File.WriteAllText(filePath, @"#include <stdint.h>
extern ""C"" {
void* UnityARKit_BoundingBox_Construct() { return nullptr; }
void UnityARKit_BoundingBox_Destruct(void*) {}
void UnityARKit_BoundingBox_StartRoomCapture(void*) {}
void UnityARKit_BoundingBox_StopRoomCapture(void*) {}
int UnityARKit_BoundingBox_GetRoomCaptureInstruction(void*) { return 0; }
void UnityARKit_BoundingBox_SetupRoomCapture(void*, int) {}
bool UnityARKit_BoundingBox_IsRoomCapturing(void*) { return false; }
void* UnityARKit_BoundingBox_GetChanges(void*, void** added, int* addedCount, void** updated, int* updatedCount, void** removed, int* removedCount)
{
    if (added != nullptr) *added = nullptr;
    if (addedCount != nullptr) *addedCount = 0;
    if (updated != nullptr) *updated = nullptr;
    if (updatedCount != nullptr) *updatedCount = 0;
    if (removed != nullptr) *removed = nullptr;
    if (removedCount != nullptr) *removedCount = 0;
    return nullptr;
}
void UnityARKit_BoundingBox_ReleaseChanges(void*) {}
}
");
    }
    private static void PatchProject(string pathToBuiltProject)
    {
        string projectPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
        var project = new PBXProject();
        project.ReadFromFile(projectPath);
        string frameworkTarget = project.GetUnityFrameworkTargetGuid();
        RemoveMissingFile(project, frameworkTarget, "Libraries/lib_burst_generated.cpp");
        RemoveMissingFile(project, frameworkTarget, "Libraries/lib_burst_generated.a");
        string stubGuid = project.FindFileGuidByProjectPath(RoomPlanStubProjectPath);
        if (string.IsNullOrEmpty(stubGuid))
        {
            stubGuid = project.AddFile(RoomPlanStubProjectPath, RoomPlanStubProjectPath);
        }
        project.AddFileToBuild(frameworkTarget, stubGuid);
        project.WriteToFile(projectPath);
    }
    private static void RemoveMissingFile(PBXProject project, string targetGuid, string projectPath)
    {
        string guid = project.FindFileGuidByProjectPath(projectPath);
        if (string.IsNullOrEmpty(guid))
        {
            return;
        }
        project.RemoveFileFromBuild(targetGuid, guid);
        project.RemoveFile(guid);
    }
}
#endif