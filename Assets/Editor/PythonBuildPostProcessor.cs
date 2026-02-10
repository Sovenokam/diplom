using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PythonGames.Editor
{
    /// <summary>
    /// Автоматически копирует Python в папку билда
    /// </summary>
    public class PythonBuildPostProcessor : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            Debug.Log("PythonBuildPostProcessor: Копирование Python в билд...");

            // Путь к Python в проекте
            string sourcePythonPath = Path.Combine(Application.dataPath, "Plugins", "Python");
            
            if (!Directory.Exists(sourcePythonPath))
            {
                Debug.LogWarning($"PythonBuildPostProcessor: Python не найден в {sourcePythonPath}");
                Debug.LogWarning("Скачайте embeddable Python и распакуйте в Assets/Plugins/Python/");
                return;
            }

            // Путь к билду
            string buildPath = Path.GetDirectoryName(report.summary.outputPath);
            string targetPythonPath = Path.Combine(buildPath, "Python");

            try
            {
                // Копируем Python в папку билда
                CopyDirectory(sourcePythonPath, targetPythonPath);
                Debug.Log($"PythonBuildPostProcessor: Python скопирован в {targetPythonPath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"PythonBuildPostProcessor: Ошибка копирования Python: {e.Message}");
            }
        }

        /// <summary>
        /// Рекурсивно копирует директорию
        /// </summary>
        private void CopyDirectory(string sourceDir, string targetDir)
        {
            // Создаем целевую директорию
            Directory.CreateDirectory(targetDir);

            // Копируем файлы
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string fileName = Path.GetFileName(file);
                string destFile = Path.Combine(targetDir, fileName);
                File.Copy(file, destFile, true);
            }

            // Рекурсивно копируем поддиректории
            foreach (string subdir in Directory.GetDirectories(sourceDir))
            {
                string dirName = Path.GetFileName(subdir);
                string destDir = Path.Combine(targetDir, dirName);
                CopyDirectory(subdir, destDir);
            }
        }
    }
}

