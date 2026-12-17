using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirplaneMode.PassportV4
{
    public sealed partial class PassportSettingsController
    {
        static readonly string[] PersonalFileNames =
        {
            PassportProfileStore.ProfileFile, PassportProfileStore.NavigationFile,
            PassportSettingsStore.FileName, PassportTicketStore.FileName,
            PassportFocusLedger.FileName, "flight-archive-v1.json", "journeys-v2.json",
            "user-settings-v1.json", AirplaneMode.Cabin.FlightWindowEventDirector.StorageFileName
        };

        static readonly string[] PersonalFileSuffixes = { "", ".bak", ".tmp", ".pre-v2-backup" };
        bool resetInProgress;

        public static bool MovePersonalDataToBackup(string directory, out string backupPath)
        {
            string root = Path.GetFullPath(directory);
            backupPath = Path.Combine(root, "personal-reset-" + Guid.NewGuid().ToString("N"));
            var moved = new List<string>();
            try
            {
                foreach (string name in PersonalFileNames)
                foreach (string suffix in PersonalFileSuffixes)
                {
                    string file = name + suffix;
                    string source = Path.Combine(root, file);
                    if (!File.Exists(source)) continue;
                    Directory.CreateDirectory(backupPath);
                    File.Move(source, Path.Combine(backupPath, file));
                    moved.Add(file);
                }
                return true;
            }
            catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException)
            {
                for (int i = moved.Count - 1; i >= 0; i--)
                {
                    string file = moved[i];
                    try { File.Move(Path.Combine(backupPath, file), Path.Combine(root, file)); }
                    catch (Exception rollback) when (rollback is IOException || rollback is UnauthorizedAccessException)
                    { Debug.LogError("Personal data reset rollback needs recovery from " + backupPath); }
                }
                return false;
            }
        }

        void ResetPersonalData()
        {
            if (resetInProgress) return;
            var archive = shell.profile.archive;
            var state = archive?.session?.state;
            if (archive?.cabin?.OwnsFocusSession == true ||
                state == AirplaneMode.CheckIn.JourneyState.CheckIn ||
                state == AirplaneMode.CheckIn.JourneyState.SeatSelect ||
                state == AirplaneMode.CheckIn.JourneyState.TicketPrinting ||
                state == AirplaneMode.CheckIn.JourneyState.Boarding)
            {
                shell.status.text = Local("Finish the current flight flow first.", "请先结束当前的航班流程。");
                return;
            }

            int sceneIndex = shell.gameObject.scene.buildIndex;
            if (sceneIndex < 0 || shell.profile.useTestStorage || archive == null ||
                archive.useTestPath ||
                !string.Equals(Path.GetFullPath(Path.GetDirectoryName(archive.SavePath)),
                               Path.GetFullPath(shell.profile.StorageDirectory), StringComparison.OrdinalIgnoreCase))
            {
                shell.status.text = Local("Personal data reset is unavailable in this scene.", "当前场景无法重置个人数据。");
                return;
            }

            // Finish all normal navigation writes before moving the profile and history.
            shell.Close();
            if (!MovePersonalDataToBackup(shell.profile.StorageDirectory, out _))
            {
                shell.OpenAt(PassportPage.S05);
                shell.status.text = Local("Reset failed. Check local storage and retry.", "重置失败，请检查本地存储后重试。");
                return;
            }

            PlayerPrefs.DeleteKey("airplane-mode.home-city-v2");
            PlayerPrefs.DeleteKey("airplane-mode.flight-selection-draft-v2");
            PlayerPrefs.Save();
            resetInProgress = true;
            SceneManager.LoadScene(sceneIndex);
        }
    }
}
