# PhoenixNG — کلاینت پروکسی ویندوز (اوپن‌سورس، MIT)

برنامه ویندوزی به سبک **v2rayN** با **WPF + .NET 8** و سه هسته واقعی:
**Xray** ، **sing-box** ، **mihomo** — دوزبانه فارسی/انگلیسی، تم روشن/تیره.

## دانلود نسخه آماده (EXE)

1. برو به صفحه **Releases** ریپو
2. آخرین `PhoenixNG-win-x64.zip` را دانلود و اکسترکت کن (شامل EXE + هر ۳ هسته)
3. `PhoenixNG.exe` را اجرا کن → سابسکریپشن اضافه کن → دابل‌کلیک روی سرور → وصل!

> انتشار نسخه جدید: `git tag v1.0.1 && git push origin v1.0.1`
> گیت‌هاب اکشن خودش روی ویندوز بیلد می‌گیرد و Release می‌سازد (فایل `.github/workflows/release.yml`).

## قابلیت‌ها

- ۹ پروتکل: VLESS / VMess / Trojan / Shadowsocks / Hysteria2 / TUIC / WireGuard / Socks / HTTP
- سابسکریپشن (دانلود و پارس واقعی)، ایمپورت از کلیپ‌برد و فایل
- ساخت کانفیگ واقعی هر ۳ هسته + اجرای هسته + نمایش لاگ زنده
- پروکسی واقعی سیستم ویندوز (Auto / Clear / PAC)
- تست پینگ (TCP handshake) و تست سرعت واقعی از طریق پروکسی
- ترافیک زنده + نمودار (هسته sing-box / mihomo از طریق clash-api)
- قوانین مسیریابی، DNS، TUN (sing-box/mihomo، نیاز به Admin)، Mux/Sniffing
- اشتراک‌گذاری با QR واقعی + کپی لینک
- سینی سیستم، هات‌کی سراسری، کامند پالت (Ctrl+K)

## بیلد از سورس (روی ویندوز)

```powershell
# روش ۱: اسکریپت (نیاز به .NET 8 SDK)
pwsh -File scripts/build.ps1 -WithCores

# روش ۲: ویژوال استودیو
# PhoenixNG.sln را باز کن و Run بزن
```

دانلود دستی هسته‌ها:

```powershell
pwsh -File scripts/download-cores.ps1 -Out src/PhoenixNG/bin/Debug/net8.0-windows/bin
```

## تست بک‌اند (بدون نیاز به ویندوز)

```bash
dotnet run --project src/PhoenixNG.Cli -c Release
```

۹ تست آفلاین: پارس لینک‌ها، سابسکریپشن، ساخت کانفیگ هر ۳ هسته، ذخیره‌سازی.

## معماری

```text
src/PhoenixNG.Core/   بک‌اند (بدون وابستگی خارجی، کراس‌پلتفرم)
  Models, Store, Logger
  LinkParser            پارس و ساخت لینک هر ۹ پروتکل
  SubscriptionService   دانلود + پارس سابسکریپشن
  XrayConfig            ساخت config.json واقعی Xray
  SingBoxConfig         ساخت config.json واقعی sing-box (+TUN +clash-api)
  MihomoConfig          ساخت config.yaml واقعی mihomo
  CoreProcess           اجرای واقعی هسته به‌عنوان پروسس
  CoreDownloader        دانلود آخرین هسته رسمی از گیت‌هاب
  SystemProxy           پروکسی واقعی ویندوز (WinINET)
  NetworkTest           پینگ TCP + تست سرعت واقعی
  TrafficService        ترافیک زنده از clash-api
src/PhoenixNG/        اپ WPF (فقط ویندوز): MainWindow + ۶ دیالوگ + تم/زبان/هات‌کی/سینی
src/PhoenixNG.Cli/    تست‌هارنس بک‌اند
scripts/           build.ps1 (ساخت EXE) + download-cores.ps1
.github/workflows/ ci.yml (تست) + release.yml (انتشار EXE)
ui-prototype/      پروتوتایپ HTML اولیه (فقط مرجع طراحی)
```

## محدودیت‌های نسخه ۱ (صادقانه)

- آمار ترافیک زنده فقط با sing-box/mihomo کار می‌کند (Xray ای‌پی‌آی ساده ندارد)
- اسکن QR از روی صفحه هنوز نیست (ایمپورت لینک هست)
- کلیدهای میانبر ثابت‌اند (قابل تنظیم در نسخه بعد)
- TUN ویندوز به اجرای ادمین نیاز دارد

## English summary

Open-source Windows proxy client (WPF + .NET 8, MIT) in the style of v2rayN,
with three real cores (Xray / sing-box / mihomo), 9 protocols, subscriptions,
real system proxy, latency/speed tests, live traffic, routing, TUN, QR share,
tray, hotkeys and command palette. Push a `v*` tag and GitHub Actions builds
and publishes the ready-to-run `PhoenixNG-win-x64.zip` release.

## License

MIT — see `LICENSE`.
