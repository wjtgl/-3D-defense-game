using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class SpywareAxisFix
{
    private const string ModelPath =
        "Assets/Boss 1/Models/Spyware.fbx";

    private const string AnimationFolder =
        "Assets/Boss 1/Animations";

    private static string OutputFolder =>
        Path.GetFullPath(
            Path.Combine(
                Application.dataPath,
                "../Library/SpywareAxisFix"
            )
        );

    [MenuItem("Tools/Quantum Breach/Fix Spyware Axis")]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            Debug.LogWarning(
                "[SpywareAxisFix] 플레이·컴파일·임포트가 " +
                "끝난 후 실행하세요."
            );
            return;
        }

        GameObject sampleObject = null;
        string reportText = "";

        try
        {
            Directory.CreateDirectory(OutputFolder);

            ModelImporter importer =
                AssetImporter.GetAtPath(ModelPath)
                as ModelImporter;

            if (importer == null)
            {
                throw new Exception(
                    $"모델을 찾을 수 없습니다: {ModelPath}"
                );
            }

            string[] animationNames =
            {
                "Move",
                "Attack",
                "Die"
            };

            // 수정 전에 대상 애니메이션 파일 확인
            foreach (string name in animationNames)
            {
                string path = $"{AnimationFolder}/{name}.anim";

                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(
                    path) == null)
                {
                    throw new Exception(
                        $"대상 애니메이션을 찾을 수 없습니다: {path}"
                    );
                }
            }

            AnimationClip[] sourceClips = LoadSourceClips();

            foreach (string name in animationNames)
            {
                if (FindSourceClip(sourceClips, name) == null)
                {
                    throw new Exception(
                        $"FBX에서 애니메이션을 찾을 수 없습니다: {name}"
                    );
                }
            }

            // 재실행 시 이전 백업을 덮어쓰지 않음
            string backupFolder = Path.Combine(
                OutputFolder,
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")
            );

            Directory.CreateDirectory(backupFolder);

            string projectRoot =
                Directory.GetParent(Application.dataPath).FullName;

            BackupFile(
                projectRoot,
                ModelPath + ".meta",
                backupFolder,
                "Spyware.fbx.meta"
            );

            foreach (string name in animationNames)
            {
                string path = $"{AnimationFolder}/{name}.anim";

                BackupFile(
                    projectRoot,
                    path,
                    backupFolder,
                    name + ".anim"
                );

                BackupFile(
                    projectRoot,
                    path + ".meta",
                    backupFolder,
                    name + ".anim.meta"
                );
            }

            reportText += $"Backup: {backupFolder}\n";

            if (importer.bakeAxisConversion ||
                !importer.preserveHierarchy)
            {
                importer.bakeAxisConversion = false;
                importer.preserveHierarchy = true;
                importer.SaveAndReimport();
            }

            GameObject model =
                AssetDatabase.LoadAssetAtPath<GameObject>(
                    ModelPath
                );

            if (model == null)
                throw new Exception("재임포트 후 모델 로드 실패");

            // 재임포트 이전의 참조를 재사용하지 않음
            sourceClips = LoadSourceClips();

            reportText +=
                $"Model root: {model.transform.localEulerAngles}\n" +
                "Available: " +
                string.Join(",", sourceClips.Select(c => c.name)) +
                "\n";

            foreach (string name in animationNames)
            {
                AnimationClip source =
                    FindSourceClip(sourceClips, name);

                if (source == null)
                {
                    throw new Exception(
                        $"재임포트 후 애니메이션 누락: {name}"
                    );
                }

                AnimationClip destination =
                    AssetDatabase.LoadAssetAtPath<AnimationClip>(
                        $"{AnimationFolder}/{name}.anim"
                    );

                if (destination == null)
                {
                    throw new Exception(
                        $"대상 애니메이션 로드 실패: {name}"
                    );
                }

                // 실제 대상에 복사하기 전에 임시 클립으로 검증
                AnimationClip testClip = new AnimationClip();

                try
                {
                    EditorUtility.CopySerialized(source, testClip);

                    sampleObject = UnityEngine.Object.Instantiate(
                        model
                    );

                    sampleObject.hideFlags =
                        HideFlags.HideAndDontSave;

                    float[] sampleTimes =
                    {
                        0f,
                        source.length * 0.25f,
                        source.length * 0.5f,
                        source.length * 0.75f,
                        source.length
                    };

                    foreach (float time in sampleTimes)
                    {
                        testClip.SampleAnimation(
                            sampleObject,
                            time
                        );

                        reportText +=
                            $"{name} {time:F3} " +
                            $"root={sampleObject.transform.localEulerAngles}\n";

                        if (Quaternion.Angle(
                            sampleObject.transform.localRotation,
                            Quaternion.identity) > 0.1f)
                        {
                            throw new Exception(
                                $"{name}의 루트 회전이 " +
                                $"0이 아닙니다. 시간={time:F3}"
                            );
                        }
                    }

                    EditorUtility.CopySerialized(
                        testClip,
                        destination
                    );

                    destination.name = name;
                    EditorUtility.SetDirty(destination);
                }
                finally
                {
                    if (sampleObject != null)
                    {
                        UnityEngine.Object.DestroyImmediate(
                            sampleObject
                        );

                        sampleObject = null;
                    }

                    UnityEngine.Object.DestroyImmediate(testClip);
                }
            }

            AssetDatabase.SaveAssets();

            File.WriteAllText(
                Path.Combine(OutputFolder, "result2.txt"),
                "PASS\n" + reportText
            );

            Debug.Log(
                "[SpywareAxisFix] 축 설정 및 애니메이션 복사 완료.\n" +
                reportText
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            try
            {
                Directory.CreateDirectory(OutputFolder);

                File.WriteAllText(
                    Path.Combine(OutputFolder, "result2.txt"),
                    "ERROR\n" + reportText + "\n" + exception
                );
            }
            catch (Exception logException)
            {
                Debug.LogWarning(
                    "[SpywareAxisFix] 오류 기록 저장 실패: " +
                    logException.Message
                );
            }
        }
        finally
        {
            if (sampleObject != null)
            {
                UnityEngine.Object.DestroyImmediate(
                    sampleObject
                );
            }
        }
    }

    private static AnimationClip[] LoadSourceClips()
    {
        return AssetDatabase.LoadAllAssetsAtPath(ModelPath)
            .OfType<AnimationClip>()
            .Where(clip => !clip.name.StartsWith("__"))
            .ToArray();
    }

    private static AnimationClip FindSourceClip(
        AnimationClip[] clips,
        string name)
    {
        return clips.FirstOrDefault(
            clip => clip.name == name ||
                    clip.name.EndsWith("|" + name)
        );
    }

    private static void BackupFile(
        string projectRoot,
        string assetPath,
        string backupFolder,
        string backupName)
    {
        string sourcePath =
            Path.Combine(projectRoot, assetPath);

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException(
                "백업할 파일을 찾을 수 없습니다.",
                sourcePath
            );
        }

        File.Copy(
            sourcePath,
            Path.Combine(backupFolder, backupName),
            false
        );
    }
}