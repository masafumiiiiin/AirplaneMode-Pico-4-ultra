using System.Globalization;
using System.Text.RegularExpressions;

namespace AirplaneMode.PassportV4
{
    internal static class PassportPageText
    {
        internal static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        internal static readonly CultureInfo SimplifiedChinese = CultureInfo.GetCultureInfo("zh-CN");



        internal static string Label(string text, bool chinese = true)
        {
            if (text == null) return null;
            if (UiTranslationTable.TryGet("Passport", text.Trim(), chinese, out var value) ||
                UiTranslationTable.TryGet("Settings", text.Trim(), chinese, out value)) return value;
            return text;
        }

        static readonly Regex Duration = new(@"\b(\d+)h\s+(\d+)m\b");
        static readonly Regex VisitCount = new(@"^(\d+) cities · (\d+) countries$");
        static readonly Regex TicketCount = new(@"^(\d+) journey tickets$");
        static readonly Regex SessionCount = new(@"^(\d+) recorded focus sessions$");

        // Only called on application-generated messages, never on editable fields or catalog names.
        internal static string Detail(string text, bool chinese = true)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string label = Label(text, chinese);
            if (!chinese || label != text) return label;
            text = VisitCount.Replace(text, "$1 个城市 · $2 个国家和地区");
            text = TicketCount.Replace(text, "$1 张航程机票");
            text = SessionCount.Replace(text, "$1 次专注");
            text = Duration.Replace(text, "$1 小时 $2 分钟");
            return text.Replace("Virtual distance", "虚拟距离")
                .Replace("Reference flight time", "参考飞行时长")
                .Replace(" km", " 公里")
                .Replace("Status", "状态")
                .Replace("Completed", "已完成")
                .Replace("Focus time", "专注时长")
                .Replace("Study dates: ", "自习日期：")
                .Replace("Scheduled: ", "参考起落时间：")
                .Replace("Not recorded", "未记录")
                .Replace("Earlier focus: ", "早期专注：")
                .Replace(" · dates/session details unavailable", " · 无日期或分次明细")
                .Replace(" · no dated details", " · 无日期明细")
                .Replace("Across focus sessions", "包含多次专注")
                .Replace("Highlight route · ", "高亮航线 · ")
                .Replace("SELECTED HOME AIRPORT", "所选常用机场")
                .Replace("Confirm airport", "确认机场");
        }
    }
}
