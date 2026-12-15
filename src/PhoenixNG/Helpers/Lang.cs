using System.Collections.Generic;

namespace PhoenixNG.Helpers;

public static class Lang
{
    public static string Cur = "fa";

    static readonly Dictionary<string, string[]> S = new()
    {
        ["subs"] = new[] { "Subscription Group", "گروه اشتراک" },
        ["routing"] = new[] { "Routing", "مسیریابی" },
        ["settings"] = new[] { "Settings", "تنظیمات" },
        ["help"] = new[] { "Help", "راهنما" },
        ["reload"] = new[] { "Reload", "بازخوانی" },
        ["add"] = new[] { "Add", "افزودن" },
        ["ping"] = new[] { "Ping", "پینگ" },
        ["speed"] = new[] { "Speed", "سرعت" },
        ["best"] = new[] { "Best", "بهترین" },
        ["stats"] = new[] { "Stats", "آمار" },
        ["servers"] = new[] { "servers", "سرور" },
        ["all"] = new[] { "All groups", "همه گروه‌ها" },
        ["type"] = new[] { "Type", "نوع" },
        ["remarks"] = new[] { "Remarks", "نام" },
        ["address"] = new[] { "Address", "آدرس" },
        ["port"] = new[] { "Port", "پورت" },
        ["transport"] = new[] { "Transport", "انتقال" },
        ["tls"] = new[] { "TLS", "TLS" },
        ["sub"] = new[] { "Sub", "اشتراک" },
        ["delay"] = new[] { "Delay", "تأخیر" },
        ["up"] = new[] { "Up", "آپلود" },
        ["down"] = new[] { "Down", "دانلود" },
        ["tup"] = new[] { "Total up", "مجموع آپلود" },
        ["tdown"] = new[] { "Total down", "مجموع دانلود" },
        ["clear"] = new[] { "Clear", "پاک" },
        ["autoref"] = new[] { "Auto refresh", "بروزرسانی خودکار" },
        ["autosc"] = new[] { "Auto scroll", "اسکرول خودکار" },
        ["proxy"] = new[] { "System proxy", "پروکسی سیستم" },
        ["route"] = new[] { "Routing", "مسیریابی" },
        ["noactive"] = new[] { "No active server — double-click one", "سرور فعالی نیست — دابل‌کلیک کن" },
        ["uptime"] = new[] { "Uptime", "مدت اتصال" },
        ["session"] = new[] { "Session", "نشست" },
        ["ok"] = new[] { "Confirm", "تأیید" },
        ["cancel"] = new[] { "Cancel", "انصراف" },
        ["yes"] = new[] { "Yes", "\u0628\u0644\u0647" },
        ["no"] = new[] { "No", "\u062E\u06CC\u0631" },
        ["emptyhint"] = new[] { "No servers yet - press Add or import from clipboard", "\u0647\u0646\u0648\u0632 \u0633\u0631\u0648\u0631\u06CC \u0646\u06CC\u0633\u062A - \u0627\u0641\u0632\u0648\u062F\u0646 \u0628\u0632\u0646 \u06CC\u0627 \u0627\u0632 \u06A9\u0644\u06CC\u067E\u200C\u0628\u0631\u062F \u0648\u0627\u0631\u062F \u06A9\u0646" },
        ["close"] = new[] { "Close", "بستن" },
        ["update"] = new[] { "Update", "بروزرسانی" },
        ["remove"] = new[] { "Remove", "حذف" },
        ["gen"] = new[] { "Generate", "ساخت" },
        ["copy"] = new[] { "Copy", "کپی" },
        ["selectfirst"] = new[] { "Select a server first", "اول یک سرور انتخاب کن" },
        ["needactive"] = new[] { "Double-click a server to activate first", "اول با دابل‌کلیک یک سرور را فعال کن" },
        ["connected"] = new[] { "Connected: ", "متصل شد: " },
        ["disconnected"] = new[] { "Disconnected", "قطع شد" },
        ["coremissing"] = new[] { "Core missing. Download it in Settings > Core.", "هسته پیدا نشد. از تنظیمات > هسته دانلود کن." },
        ["import"] = new[] { "Import from clipboard", "وارد کردن از کلیپ‌برد" },
        ["setactive"] = new[] { "Set as active server", "تنظیم به‌عنوان سرور فعال" },
        ["qr"] = new[] { "Show QR / Share", "نمایش QR / اشتراک" },
        ["export"] = new[] { "Copy share link", "کپی لینک اشتراک" },
        ["px_clear"] = new[] { "Clear system proxy", "پاک کردن پروکسی سیستم" },
        ["px_auto"] = new[] { "Auto configure proxy", "تنظیم خودکار پروکسی" },
        ["px_pac"] = new[] { "PAC mode", "حالت PAC" },
        ["px_keep"] = new[] { "Do not change", "عدم تغییر" },
        ["rt_global"] = new[] { "Global", "سراسری" },
        ["rt_white"] = new[] { "Whitelist bypass", "عبور از لیست سفید" },
        ["rt_black"] = new[] { "Blacklist", "لیست سیاه" },
        ["rt_custom"] = new[] { "Custom rules", "قوانین سفارشی" },
        ["title_subs"] = new[] { "Subscription groups", "گروه‌های اشتراک" },
        ["title_route"] = new[] { "Routing rules", "قوانین مسیریابی" },
        ["title_set"] = new[] { "Settings", "تنظیمات" },
        ["title_share"] = new[] { "Share server", "اشتراک‌گذاری سرور" },
        ["title_cmd"] = new[] { "Commands (Ctrl+K)", "دستورات (Ctrl+K)" },
        ["tab_gen"] = new[] { "General", "عمومی" },
        ["tab_ports"] = new[] { "Ports", "پورت‌ها" },
        ["tab_tun"] = new[] { "TUN", "TUN" },
        ["tab_dns"] = new[] { "DNS", "DNS" },
        ["tab_core"] = new[] { "Core", "هسته" },
        ["tab_hot"] = new[] { "Hotkeys", "کلیدها" },
        ["save_qr"] = new[] { "Save QR", "ذخیره QR" },
    };

    public static string G(string k)
    {
        if (S.TryGetValue(k, out var v)) return Cur == "fa" ? v[1] : v[0];
        return k;
    }
}
