using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using AirplaneMode.Flights;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AirplaneMode.PassportV4
{
    // Scene UI shares the Passport preference. Translation happens at the display boundary,
    // so airport data, saved journeys, object names and input values remain canonical.
    [DefaultExecutionOrder(10000)]
    public sealed class SceneLanguage : MonoBehaviour
    {
        static SceneLanguage instance;
        static readonly HashSet<string> SceneCanvases = new(StringComparer.Ordinal)
        {
            "RoomSetupCanvas", "Cabin focus · world-space controls",
            "CabinControlsCanvas", "CheckInCanvas", "CabinFocus", "ArrivalCard",
            "Arrival card · world-space glass", "PassportHoverLabel", "GlobeHoverLabel",
            "CollectionHoverLabel", "CheckInHoverLabel", "K2 live subscribed flight screen"
        };

        readonly List<Transform> roots = new();
        readonly List<TMP_Text> tmpLabels = new();
        readonly List<Text> legacyLabels = new();
        readonly Dictionary<Component, (string source, string rendered, bool chinese)> labels = new();
        readonly List<Component> removedLabels = new();
        bool chinese;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (instance != null) return;
            var owner = new GameObject("Scene language");
            DontDestroyOnLoad(owner);
            instance = owner.AddComponent<SceneLanguage>();
        }

        void Awake()
        {
            var settings = new PassportSettingsStore(Path.Combine(Application.persistentDataPath, "airplane-mode"));
            chinese = settings.Load() && settings.Data.language == "zh";
            SceneManager.sceneLoaded += CollectScene;
            foreach (var scene in SceneManager.GetAllScenes())
                if (scene.isLoaded) CollectScene(scene, LoadSceneMode.Additive);
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= CollectScene;
            if (instance == this) instance = null;
        }

        internal static void SetLanguage(string language)
        {
            if (instance == null) return;
            instance.chinese = language == "zh";
            instance.Refresh();
        }

        void CollectScene(Scene scene, LoadSceneMode mode)
        {
            roots.RemoveAll(root => root == null);
            removedLabels.Clear();
            foreach (var key in labels.Keys)
                if (key == null) removedLabels.Add(key);
            foreach (var key in removedLabels) labels.Remove(key);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var flight in root.GetComponentsInChildren<FlightSelectionPanelController>(true))
                    AddRoot(flight.flightSelectionRoot);
                foreach (var node in root.GetComponentsInChildren<Transform>(true))
                    if (SceneCanvases.Contains(node.name)) AddRoot(node);
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true))
                    if (canvas.isRootCanvas && canvas.GetComponentInParent<PassportShellController>(true) == null)
                        AddRoot(canvas.transform);
            }
        }

        void AddRoot(Transform root)
        {
            if (root == null || roots.Exists(existing => root.IsChildOf(existing))) return;
            roots.RemoveAll(existing => existing.IsChildOf(root));
            roots.Add(root);
        }

        void LateUpdate() => Refresh();

        void Refresh()
        {
            foreach (var root in roots)
            {
                if (root == null || !root.gameObject.activeInHierarchy) continue;
                root.GetComponentsInChildren(false, tmpLabels);
                foreach (var label in tmpLabels)
                {
                    if (!label.isActiveAndEnabled) continue;
                    var input = label.GetComponentInParent<TMP_InputField>();
                    if (input != null && input.textComponent == label) continue;
                    var result = Render(label, label.text);
                    if (result != label.text) label.text = result;
                }

                root.GetComponentsInChildren(false, legacyLabels);
                foreach (var label in legacyLabels)
                {
                    if (!label.isActiveAndEnabled) continue;
                    var input = label.GetComponentInParent<InputField>();
                    if (input != null && input.textComponent == label) continue;
                    var result = Render(label, label.text);
                    if (result != label.text) label.text = result;
                }
            }

            // Result cards are rebuilt by the flight controller, including during the same scene.
            if (Time.frameCount % 120 != 0) return;
            removedLabels.Clear();
            foreach (var key in labels.Keys)
                if (key == null) removedLabels.Add(key);
            foreach (var key in removedLabels) labels.Remove(key);
        }

        string Render(Component label, string current)
        {
            string source = current;
            if (labels.TryGetValue(label, out var previous))
            {
                if (current == previous.rendered)
                {
                    if (previous.chinese == chinese) return current;
                    source = previous.source;
                }
                else if (current == previous.source && previous.chinese == chinese)
                    return previous.rendered;
            }

            string translated = SceneLanguageText.Translate(source, chinese);
            labels[label] = (source, translated, chinese);
            return translated;
        }
    }

    static class SceneLanguageText
    {


        static readonly Regex Duration = new(@"^(?<m>\d+) min(?<suffix> focus| longer| shorter| left)?$", RegexOptions.CultureInvariant);
        static readonly Regex Hours = new(@"^(?<h>\d+)h(?: (?<m>\d+)m)?$", RegexOptions.CultureInvariant);
        static readonly Regex Minutes = new(@"^(?<m>\d+)m$", RegexOptions.CultureInvariant);
        static readonly Regex MatchDuration = new(@"^(?:Match duration: |最佳匹配 · )(?<m>\d+)(?: min|m)$", RegexOptions.CultureInvariant);
        static readonly Regex Forecast = new(@"^Arrive in (\d+) min · (\d+) min focus after arrival$", RegexOptions.CultureInvariant);
        static readonly Regex Day = new(@"^([+-]\d+) 天$", RegexOptions.CultureInvariant);
        static readonly Regex EnglishClock = new(@"^(Departs|Arrives) (\d\d:\d\d|—)(?: (local|UTC))?$", RegexOptions.CultureInvariant);
        static readonly Regex RecordedClock = new(@"^(起飞|到达)  (\d\d:\d\d|未记录)( 当地| UTC)?$", RegexOptions.CultureInvariant);
        static readonly Regex MealStatus = new(@"^机餐还有 (\d\d:\d\d:\d\d)$", RegexOptions.CultureInvariant);

        internal static string Translate(string value, bool chinese)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (UiTranslationTable.TryGet("Scene", value, chinese, out var translated)) return translated;

            if (value.StartsWith("Flights to ", StringComparison.Ordinal))
                return UiTranslationTable.Format("FlightsTo", chinese, "Flights to {0}", value.Substring(11));
            if (value.StartsWith("From: ", StringComparison.Ordinal))
                return UiTranslationTable.Format("From", chinese, "From: {0}", Translate(value.Substring(6), chinese));
            if (value.StartsWith("To: ", StringComparison.Ordinal))
                return UiTranslationTable.Format("To", chinese, "To: {0}", Translate(value.Substring(4), chinese));
            if (value.EndsWith(" left after this session", StringComparison.Ordinal))
            {
                string remaining = value.Substring(0, value.Length - " left after this session".Length);
                return UiTranslationTable.Format("ProgressRemaining", chinese, "{0} left after this session", Translate(remaining, chinese));
            }
            var clock = EnglishClock.Match(value);
            if (clock.Success)
            {
                string operation = clock.Groups[1].Value;
                string zone = clock.Groups[3].Value switch
                {
                    "local" => UiTranslationTable.Format("LocalTimeSuffix", chinese, " local"),
                    "UTC" => " UTC",
                    _ => ""
                };
                return UiTranslationTable.Format(operation, chinese, operation + " {0}{1}", clock.Groups[2].Value, zone);
            }
            var hours = Hours.Match(value);
            if (hours.Success)
            {
                string hour = hours.Groups["h"].Value;
                string minute = hours.Groups["m"].Value;
                return minute.Length == 0
                    ? UiTranslationTable.Format("Hours", chinese, "{0}h", hour)
                    : UiTranslationTable.Format("HoursMinutes", chinese, "{0}h {1}m", hour, chinese ? int.Parse(minute) : minute);
            }
            var minutes = Minutes.Match(value);
            if (minutes.Success)
                return UiTranslationTable.Format("Minutes", chinese, "{0}m", minutes.Groups["m"].Value);

            if (chinese)
            {
                if (value.StartsWith("Last arrival\n", StringComparison.Ordinal)) return "最近抵达\n"+value.Substring(13);
                if (value.StartsWith("Home airport\n", StringComparison.Ordinal)) return "常用机场\n"+value.Substring(13);
                if (value.StartsWith("Previously visited\n", StringComparison.Ordinal)) return "曾到访\n"+value.Substring(19);
                if (value.StartsWith("Last arrival · ", StringComparison.Ordinal))return "最近一次抵达 · "+value.Substring("Last arrival · ".Length);
                if (value.StartsWith("Home airport · ", StringComparison.Ordinal))return "常用机场 · "+value.Substring("Home airport · ".Length);
                if (value.EndsWith("% complete", StringComparison.Ordinal)) return "已完成 " + value.Substring(0, value.Length - 9);
                if (value.EndsWith(" min remaining · saved preferences", StringComparison.Ordinal))
                    return "剩余 " + value.Substring(0, value.IndexOf(' ')) + " 分钟 · 已保存偏好";
                var match = Duration.Match(value);
                if (match.Success)
                {
                    var time = match.Groups["m"].Value + " 分钟";
                    return match.Groups["suffix"].Value switch
                    {
                        " focus" => "专注 " + time, " longer" => "长 " + time,
                        " shorter" => "短 " + time, " left" => "剩余 " + time, _ => time
                    };
                }
                if(value.StartsWith("Match duration: ",StringComparison.Ordinal)&&value.Contains("h "))
                    return "匹配时长："+value.Substring("Match duration: ".Length);
                match = MatchDuration.Match(value);
                if (match.Success) return (value.StartsWith("最佳匹配", StringComparison.Ordinal) ? "最佳匹配 · " : "匹配时长：") + match.Groups["m"].Value + " 分钟";
                match = Forecast.Match(value);
                if (match.Success) return $"{match.Groups[1].Value} 分钟后抵达 · 抵达后继续专注 {match.Groups[2].Value} 分钟";
            }
            else
            {
                var match = RecordedClock.Match(value);
                if (match.Success)
                {
                    string recordedTime = match.Groups[2].Value;
                    string zone = match.Groups[3].Value;
                    return (match.Groups[1].Value == "起飞" ? "Departs  " : "Arrives  ") +
                           (recordedTime == "未记录" ? "Unrecorded" : recordedTime) + (zone == " 当地" ? " local" : zone);
                }
                match = Day.Match(value);
                if (match.Success) return match.Groups[1].Value + (Math.Abs(int.Parse(match.Groups[1].Value)) == 1 ? " day" : " days");
                if (value.StartsWith("大圆距离  ", StringComparison.Ordinal)) return "Distance  " + value.Substring(6);
                if (value.StartsWith("航程距离 ", StringComparison.Ordinal)) return "Distance " + value.Substring(5);
                if (value.StartsWith("最佳匹配 · ", StringComparison.Ordinal)) return "Best match · " + value.Substring(7);
                if (value.StartsWith("机餐于 ", StringComparison.Ordinal)) return "Meal at " + value.Substring(4);
                if (value.StartsWith("真实桌面", StringComparison.Ordinal) ||
                    value.StartsWith("虚拟桌面", StringComparison.Ordinal) ||
                    value.StartsWith("桌面未识别", StringComparison.Ordinal) ||
                    value.Contains(" · "))
                {
                    string[] parts = value.Replace(" + ", " · ").Split(new[] { " · " }, StringSplitOptions.None);
                    bool changed = false;
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (!UiTranslationTable.TryGet("Scene", parts[i], false, out string part)) continue;
                        parts[i] = part;
                        changed = true;
                    }
                    if (changed) return string.Join(" · ", parts);
                }
            }

            if (value.Contains('\n'))
            {
                var lines = value.Split('\n');
                for (int i = 0; i < lines.Length; i++) lines[i] = Translate(lines[i], chinese);
                return string.Join("\n", lines);
            }
            if (value.Contains(" · ", StringComparison.Ordinal))
            {
                var parts = value.Split(new[] { " · " }, StringSplitOptions.None);
                for (int i = 0; i < parts.Length; i++) parts[i] = Translate(parts[i], chinese);
                return string.Join(" · ", parts);
            }
            var countdown = MealStatus.Match(value);
            return countdown.Success ? countdown.Groups[1].Value : value;
        }
    }
}
