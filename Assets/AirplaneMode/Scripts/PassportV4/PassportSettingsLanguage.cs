using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AirplaneMode.PassportV4
{
    public sealed partial class PassportSettingsController
    {
        readonly Dictionary<TMP_Text, string> originalLabels = new();



        bool layoutResetConsent;

        void OnEnable()
        {
            if (shell != null) shell.TemporaryStateCancelled += ClearLayoutConsent;
        }

        void OnDisable()
        {
            if (shell != null) shell.TemporaryStateCancelled -= ClearLayoutConsent;
            ClearLayoutConsent();
        }

        void ClearLayoutConsent() => layoutResetConsent = false;

        bool HandleLayoutReset(PassportNavButton action)
        {
            if (shell.PreviewEnabled || shell.Current != PassportPage.S06 && shell.Current != PassportPage.S05) return false;
            if (action.group == "ResetConsent")
            {
                layoutResetConsent = !layoutResetConsent;
                RenderLayoutReset();
                return true;
            }

            if (action.name != "Confirm reset") return false;
            if (!layoutResetConsent) return true;
            if (shell.Current == PassportPage.S05)
            {
                ResetPersonalData();
                return true;
            }
            var cabin = shell.profile.archive?.cabin;
            var home = cabin?.home;
            var placement = home?.placement;
            if (cabin != null && cabin.OwnsFocusSession)
            {
                shell.status.text = Local("End the current focus session first.", "请先结束当前专注。");
                return true;
            }

            if (placement == null || !placement.Confirmed || !placement.LayoutValid)
            {
                shell.status.text = Local("Rescan the desk to restore the layout.", "请重新扫描桌面后恢复布局。");
                return true;
            }

            placement.UpdateLayout();
            home.Refresh();
            shell.RestoreDefaultPanelLayout();
            shell.Back();
            shell.status.text = Local("Spatial layout restored.", "已恢复空间布局。");
            return true;
        }

        void RenderLayoutReset()
        {
            if (shell.Current != PassportPage.S06 && shell.Current != PassportPage.S05) return;
            foreach (var action in shell.pages[(int)PassportPage.S06].GetComponentsInChildren<PassportNavButton>(true))
            {
                var button = action.GetComponent<UnityEngine.UI.Button>();
                if (action.name == "Confirm reset")
                    button.interactable = layoutResetConsent;
                if (action.group == "ResetConsent")
                    button.image.material = layoutResetConsent ? shell.selectedButton : shell.normalButton;
            }
        }

        internal bool Chinese => store?.Data?.language == "zh";

        internal string Local(string english, string chinese) =>
            UiTranslationTable.TryGet("Settings", english, Chinese, out string value) ? value : Chinese ? chinese : english;

        void LocalizeSettingsPage()
        {
            var page = shell.pages[(int)shell.Current];
            foreach (var text in page.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!originalLabels.TryGetValue(text, out string original))
                    originalLabels[text] = original = text.text;
                if (original == "简体中文") original = "Simplified Chinese";
                if (UiTranslationTable.TryGet("Settings", original, Chinese, out string translated))
                    text.text = translated;
            }

            string title = UiTranslationTable.Text("Settings", PassportShellController.PageTitle(shell.Current), Chinese);
            shell.heading.text = (Chinese ? "护照 · " : "PASSPORT · ") + title;
        }
    }
}
