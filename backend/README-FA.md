# راه‌اندازی Backend مرکزی Minecraft Server Hub

Backend با PHP 8.2+ و MySQL 8+ ساخته شده است. برنامه ویندوزی فقط با API کار می‌کند؛ اطلاعات اتصال MySQL فقط روی سرور نگهداری می‌شوند.

## نیازمندی‌ها

- PHP 8.2 یا جدیدتر با افزونه‌های `pdo_mysql`, `fileinfo`, `json`, `mbstring`.
- MySQL 8 یا MariaDB سازگار.
- HTTPS فعال.
- امکان بازنویسی URL با Apache `.htaccess` یا تنظیم معادل در وب‌سرور.

## نصب روی هاست

۱. یک دیتابیس MySQL و کاربر مخصوص آن بساز.
۲. فایل `database/schema.sql` را در phpMyAdmin یا خط فرمان MySQL اجرا کن.
۳. پوشه `backend/public` را به‌عنوان Document Root دامنه یا زیردامنه API قرار بده؛ برای نمونه `api.example.com`.
۴. پوشه `backend/storage` باید خارج از Document Root بماند و PHP امکان نوشتن در `storage/uploads` را داشته باشد.
۵. فایل `.env.example` را به `.env` تبدیل کن و اطلاعات واقعی را وارد کن. فایل `.env` را هرگز در GitHub قرار نده.
۶. مقدار `JWT_SECRET` را با یک رشته تصادفی طولانی (حداقل ۳۲ نویسه) جایگزین کن.
۷. مقدار `APP_BASE_URL` را فقط دامنه اصلی API قرار بده، مانند `https://api.example.com`.
۸. در PHP هاست، برای آپلودهای بزرگ‌تر مقادیر مناسب بگذار؛ برای نمونه `upload_max_filesize=256M` و `post_max_size=260M`.
۹. آدرس `https://api.example.com/api/v1/health` را باز کن. پاسخ موفق باید `database: connected` داشته باشد.
۱۰. در برنامه ویندوزی در صفحه Settings، مقدار `Central API URL` را `https://api.example.com/api/v1` وارد کن.

اگر هاست فقط یک `public_html` دارد، بهتر است برای API یک زیردامنه با Document Root مجزا تعریف شود تا پوشه `storage` در معرض وب نباشد. پوشه آپلود را داخل `public` قرار نده.

## حساب مدیر اولیه

در `.env` مقدار `ADMIN_BOOTSTRAP_EMAIL` را برابر ایمیلی بگذار که قرار است مدیر پروژه باشد. بعد با همان ایمیل از داخل برنامه ثبت‌نام کن. فقط همان ایمیل نقش `admin` می‌گیرد. این مقدار را محرمانه نگه دار.

## مسیرهای API

| Method | Route | کاربرد | دسترسی |
|---|---|---|---|
| GET | `/api/v1/health` | سلامت API و اتصال DB | عمومی |
| POST | `/api/v1/auth/register` | ثبت‌نام | عمومی |
| POST | `/api/v1/auth/login` | ورود و دریافت Token | عمومی |
| GET | `/api/v1/servers` | فهرست سرورهای تأییدشده | عمومی |
| POST | `/api/v1/servers` | پیشنهاد سرور برای بررسی | کاربر واردشده |
| GET | `/api/v1/resources?type=schematic` | منابع تأییدشده هر دسته | عمومی |
| POST | `/api/v1/resources` | ارسال فایل برای بررسی | کاربر واردشده |
| GET | `/api/v1/download/{id}` | دانلود منبع تأییدشده | عمومی |
| POST | `/api/v1/admin/resources/{id}/approve` | تأیید منبع | مدیر/ناظر |
| POST | `/api/v1/admin/resources/{id}/reject` | رد منبع | مدیر/ناظر |
| POST | `/api/v1/admin/servers/{id}/approve` | تأیید سرور | مدیر/ناظر |
| POST | `/api/v1/admin/servers/{id}/reject` | رد سرور | مدیر/ناظر |

درخواست‌های محافظت‌شده باید هدر زیر را داشته باشند:

`Authorization: Bearer <token>`

## تأیید آیتم‌ها

منابع و پیشنهادهای سرور ابتدا در وضعیت `pending` ثبت می‌شوند. مدیر می‌تواند با توکن خودش درخواست POST به مسیر تأیید/رد بفرستد. نمونه PowerShell برای تأیید:

```powershell
$headers = @{ Authorization = "Bearer YOUR_ADMIN_TOKEN" }
Invoke-RestMethod -Method Post -Uri "https://api.example.com/api/v1/admin/servers/1/approve" -Headers $headers
```

برای منبع نیز به جای `servers` از `resources` استفاده کن.

## فرمت‌های مجاز آپلود

- schematic: `.schem`, `.schematic`, `.litematic`
- resource_pack: `.zip`
- mod: `.jar`
- modpack: `.zip`, `.mrpack`

فایل‌های اجرایی عمومی مانند `.exe`, `.msi`, `.bat` پذیرفته نمی‌شوند. با این حال، فایل ماد JAR همچنان کد اجرایی است؛ قبل از انتشار، فایل‌های ارسالی باید بررسی و در صورت امکان اسکن شوند. اسکن به‌تنهایی تضمین امنیت نیست.

## نکات امنیتی قبل از انتشار عمومی

- HTTPS را اجباری کن.
- مقدار `JWT_SECRET` را قوی و محرمانه نگه دار.
- از دیتابیس و پوشه uploads نسخه پشتیبان بگیر.
- محدودیت حجم و تعداد درخواست‌ها را در وب‌سرور نیز اعمال کن.
- برای انتشار واقعی، صف بررسی مدیر و اسکن فایل‌ها را فعال نگه دار.
- در برنامه دسکتاپ هیچ نام کاربری/رمز MySQL یا کلید مدیر قرار نده.
- برای کاربران، نقش `user` کافی است؛ مدیران/ناظران را فقط از طریق تنظیمات سرور تعیین کن.
