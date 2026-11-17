using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;

public static class FixInterruptGround
{
    private const string PrefabPath =
        "Assets/New_Art/Towers/Interrupts/" +
        "Interrupt_LV1/Prefabs/Interrupt_LV1.prefab";

    private static string OutputFolder =>
        Path.GetFullPath(
            Path.Combine(
                Application.dataPath,
                "../Library/InterruptGroundFix"
            )
        );

    private static float Bottom(GameObject go)
    {
        Renderer[] renderers =
            go.GetComponentsInChildren<Renderer>(true);

        if (renderers.Length == 0)
            throw new Exception("프리팹에 Renderer가 없습니다.");

        return renderers.Min(
            renderer => renderer.bounds.min.y
        );
    }

    [MenuItem("Tools/Quantum Breach/Fix Interrupt LV1 Ground")]
    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling ||
            EditorApplication.isUpdating)
        {
            Debug.LogWarning(
                "[InterruptGround] 플레이·컴파일·임포트가 " +
                "끝난 후 실행하세요."
            );
            return;
        }

        GameObject go = null;

        try
        {
            string projectRoot =
                Directory.GetParent(Application.dataPath).FullName;

            string sourcePath =
                Path.Combine(projectRoot, PrefabPath);

            if (!File.Exists(sourcePath))
            {
                throw new FileNotFoundException(
                    "Interrupt Lv.1 프리팹을 찾을 수 없습니다.",
                    sourcePath
                );
            }

            Directory.CreateDirectory(OutputFolder);

            // 기존 백업을 덮어쓰지 않도록 실행별 파일 생성
            string backupName =
                "Before_" +
                DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") +
                ".prefab";

            string backupPath =
                Path.Combine(OutputFolder, backupName);

            File.Copy(sourcePath, backupPath, false);

            go = PrefabUtility.LoadPrefabContents(PrefabPath);

            if (go.transform.childCount != 1)
            {
                throw new Exception(
                    "프리팹의 최상위 자식이 1개인 구조에서만 " +
                    "바닥 높이를 보정할 수 있습니다."
                );
            }

            Transform child = go.transform.GetChild(0);

            float before =
                Bottom(go) - go.transform.position.y;

            Vector3 oldPosition = child.localPosition;

            child.position += Vector3.up * -before;

            float after =
                Bottom(go) - go.transform.position.y;

            if (Mathf.Abs(after) > 0.0001f)
            {
                throw new Exception(
                    $"바닥 정렬 검증 실패: {after}"
                );
            }

            Vector3 correctedPosition = child.localPosition;

            PrefabUtility.SaveAsPrefabAsset(
                go,
                PrefabPath,
                out bool saved
            );

            if (!saved)
                throw new Exception("프리팹 저장에 실패했습니다.");

            PrefabUtility.UnloadPrefabContents(go);
            go = null;

            // 저장된 프리팹을 다시 열어 결과 확인
            go = PrefabUtility.LoadPrefabContents(PrefabPath);

            float check =
                Bottom(go) - go.transform.position.y;

            if (Mathf.Abs(check) > 0.0001f)
            {
                throw new Exception(
                    $"저장 후 바닥 높이 검증 실패: {check}\n" +
                    $"백업: {backupPath}"
                );
            }

            string report =
                "PASS: 바닥 높이 보정 및 재로드 검증 완료.\n" +
                $"Before bottom={before}\n" +
                $"After bottom={check}\n" +
                $"Visual position before={oldPosition:F6}\n" +
                $"Visual position after={correctedPosition:F6}\n" +
                $"Backup={backupPath}";

            File.WriteAllText(
                Path.Combine(OutputFolder, "Complete.txt"),
                report
            );

            Debug.Log(
                "[InterruptGround] 바닥 높이 보정 완료.\n" +
                report
            );
        }
        catch (Exception exception)
        {
            // 파일 기록이 실패해도 원래 오류를 Console에 남김
            Debug.LogException(exception);

            try
            {
                Directory.CreateDirectory(OutputFolder);

                File.WriteAllText(
                    Path.Combine(OutputFolder, "Error.txt"),
                    exception.ToString()
                );
            }
            catch (Exception logException)
            {
                Debug.LogWarning(
                    "[InterruptGround] 오류 파일 저장 실패: " +
                    logException.Message
                );
            }
        }
        finally
        {
            if (go != null)
                PrefabUtility.UnloadPrefabContents(go);
        }
    }
}