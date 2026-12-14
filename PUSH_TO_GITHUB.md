# پوش امن به گیت‌هاب از روی ویندوز خودت (بدون گذاشتن توکن در چت)

این روش توکن را در چت و در کد نمی‌گذارد و گیت‌هاب هم بلاکت نمی‌کند.

## روش پیشنهادی: GitHub Desktop
1. GitHub Desktop را نصب کن و با اکانتت لاگین کن (توکن دستی لازم نیست)
2. Add > Clone و آدرس ریپو را بده
3. فایل‌های این پوشه `windows-app` را داخلش کپی کن
4. Commit + Push

## روش دوم: خط فرمان با Credential Manager (توکن فقط روی PC خودت)
1. در گیت‌هاب یک توکن جدید بساز (Settings > Developer settings > Personal access tokens > Fine-grained):
   - فقط دسترسی Contents: Read and Write به همان یک ریپو
   - تاریخ انقضا کوتاه (7 روز)
2. روی ویندوز خودت:
```powershell
git init
git add .
git commit -m "start windows app"
git branch -M main
git remote add origin https://github.com/USERNAME/REPO.git
git push -u origin main
```
3. وقتی یوزر/پسورد خواست: یوزر = یوزرنیم گیت‌هاب، پسورد = همان توکن (فقط روی PC خودت تایپ کن، نه در چت)

بعد از پوش موفق، آن توکن را Revoke کن و در صورت نیاز یکی تازه بساز.
