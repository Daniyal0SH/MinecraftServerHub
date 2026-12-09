namespace MinecraftServerHub.Services;

public static class LocalizationService
{
    private static readonly Dictionary<string, Dictionary<string, string>> Texts = new()
    {
        ["fa"] = new()
        {
            ["dashboard"]="داشبورد", ["servers"]="فهرست سرورها", ["library"]="کتابخانه منابع", ["settings"]="تنظیمات",
            ["dashboardSub"]="سرورها را پیدا کن و منابع ماینکرفت را مرور کن", ["serversSub"]="سرورهای فهرست مرکزی را بررسی و بر اساس پینگ مرتب کن",
            ["librarySub"]="شماتیک، ریسورس پک، ماد و مادپک", ["settingsSub"]="زبان، اتصال مرکزی و حساب کاربری",
            ["refresh"]="بروزرسانی", ["addServer"]="افزودن سرور", ["join"]="ورود به سرور", ["search"]="جستجوی سرور...",
            ["server"]="سرور", ["address"]="آدرس", ["status"]="وضعیت", ["ping"]="پینگ", ["players"]="بازیکنان", ["version"]="نسخه",
            ["online"]="آنلاین", ["offline"]="آفلاین", ["notChecked"]="بررسی نشده", ["totalServers"]="کل سرورها", ["onlineServers"]="سرورهای آنلاین",
            ["lowestPing"]="کمترین پینگ", ["directory"]="فهرست مرکزی", ["localServers"]="سرورهای محلی", ["resources"]="منابع منتشرشده",
            ["addResource"]="افزودن منبع", ["type"]="نوع", ["title"]="عنوان", ["description"]="توضیحات", ["author"]="سازنده", ["gameVersion"]="نسخه بازی",
            ["schematic"]="شماتیک", ["resource_pack"]="ریسورس پک", ["mod"]="ماد", ["modpack"]="مودپک", ["download"]="دانلود",
            ["apiUrl"]="آدرس API مرکزی", ["interval"]="فاصله بررسی سرورها (ثانیه)", ["email"]="ایمیل", ["password"]="رمز عبور",
            ["login"]="ورود حساب", ["register"]="ثبت‌نام", ["save"]="ذخیره تنظیمات", ["connected"]="متصل به فهرست مرکزی", ["localMode"]="حالت محلی",
            ["apiHint"]="برای همگام‌سازی آنلاین، آدرس API نصب‌شده روی هاست خود را وارد کن.", ["noServers"]="هنوز سروری در فهرست نیست. می‌توانی سرور محلی اضافه کنی یا API مرکزی را تنظیم کنی.",
            ["noResources"]="برای این دسته هنوز منبعی منتشر نشده است.", ["ready"]="آماده", ["checking"]="در حال بررسی سرورها...", ["uploading"]="در حال ارسال منبع...",
            ["name"]="نام", ["host"]="نشانی سرور", ["port"]="پورت", ["cancel"]="انصراف", ["chooseFile"]="انتخاب فایل", ["file"]="فایل",
            ["loginNeeded"]="برای ارسال منبع ابتدا وارد حساب شو.", ["copyJoin"]="آدرس سرور کپی شد؛ لانچر ماینکرافت باز می‌شود.", ["apiUnavailable"]="اتصال به فهرست مرکزی برقرار نشد؛ سرورهای محلی نمایش داده می‌شوند.",
            ["serverSaved"]="سرور محلی ذخیره شد.", ["settingsSaved"]="تنظیمات ذخیره شد.", ["loginOk"]="ورود موفق بود.", ["uploadOk"]="منبع برای بررسی مدیر ارسال شد.",
            ["sortHint"]="سرورهای آنلاین با کمترین پینگ در ابتدای فهرست قرار می‌گیرند.", ["joinNote"]="در نسخه فعلی، دکمه ورود آدرس را کپی و لانچر را باز می‌کند؛ اتصال مستقیم یک‌کلیکی Java به پل ارتباطی لانچر نیاز دارد.",
            ["centralNote"]="جستجوی خودکار از فهرست مرکزی سرورهای ثبت‌شده انجام می‌شود؛ اسکن کل اینترنت برای یافتن تمام سرورها ممکن و قابل‌اعتماد نیست.",
            ["category"]="دسته‌بندی", ["featured"]="ویژه", ["searchLibrary"]="جستجوی منابع...", ["logout"]="خروج از حساب", ["notConnected"]="پیکربندی نشده",
            ["accountSubtitle"]="برای ارسال منابع، حساب بساز یا وارد حساب خودت شو.", ["dbSecurityNote"]="دیتابیس مرکزی MySQL روی هاست پروژه قرار می‌گیرد. برنامه فقط از API امن HTTPS استفاده می‌کند و رمز دیتابیس داخل فایل اجرایی قرار نمی‌گیرد.",
            ["signedIn"]="واردشده با:", ["enterCredentials"]="ایمیل و رمز عبور را وارد کن.", ["duplicateServer"]="این سرور قبلاً در فهرست تو وجود دارد.", ["selectServer"]="ابتدا یک سرور انتخاب کن.",
            ["selectResource"]="ابتدا یک منبع انتخاب کن.", ["serverSubmitted"]="سرور برای بررسی به فهرست مرکزی ارسال شد.", ["directJoinFallback"]="آدرس کپی شد. لانچر ماینکرافت را باز کن و آن را در Multiplayer وارد کن.",
            ["refreshFailed"]="بروزرسانی ناموفق بود.", ["footer"]="Minecraft Server Hub · فهرست سرورها و کتابخانه منابع"
        },
        ["en"] = new()
        {
            ["dashboard"]="Dashboard", ["servers"]="Server Browser", ["library"]="Resource Library", ["settings"]="Settings",
            ["dashboardSub"]="Discover servers and browse Minecraft resources", ["serversSub"]="Check the central directory and sort servers by ping",
            ["librarySub"]="Schematics, resource packs, mods and modpacks", ["settingsSub"]="Language, central API and account",
            ["refresh"]="Refresh", ["addServer"]="Add server", ["join"]="Join server", ["search"]="Search servers...",
            ["server"]="Server", ["address"]="Address", ["status"]="Status", ["ping"]="Ping", ["players"]="Players", ["version"]="Version",
            ["online"]="Online", ["offline"]="Offline", ["notChecked"]="Not checked", ["totalServers"]="Total servers", ["onlineServers"]="Online servers",
            ["lowestPing"]="Lowest ping", ["directory"]="Central directory", ["localServers"]="Local servers", ["resources"]="Published resources",
            ["addResource"]="Add resource", ["type"]="Type", ["title"]="Title", ["description"]="Description", ["author"]="Author", ["gameVersion"]="Game version",
            ["schematic"]="Schematic", ["resource_pack"]="Resource pack", ["mod"]="Mod", ["modpack"]="Modpack", ["download"]="Download",
            ["apiUrl"]="Central API URL", ["interval"]="Server check interval (seconds)", ["email"]="Email", ["password"]="Password",
            ["login"]="Sign in", ["register"]="Register", ["save"]="Save settings", ["connected"]="Connected to central directory", ["localMode"]="Local mode",
            ["apiHint"]="For online sync, enter the API URL deployed on your hosting.", ["noServers"]="No servers yet. Add a local server or configure the central API.",
            ["noResources"]="No resources have been published in this category yet.", ["ready"]="Ready", ["checking"]="Checking servers...", ["uploading"]="Uploading resource...",
            ["name"]="Name", ["host"]="Server address", ["port"]="Port", ["cancel"]="Cancel", ["chooseFile"]="Choose file", ["file"]="File",
            ["loginNeeded"]="Sign in before submitting a resource.", ["copyJoin"]="Server address copied; opening Minecraft Launcher.", ["apiUnavailable"]="Central directory is unavailable; showing local servers.",
            ["serverSaved"]="Local server saved.", ["settingsSaved"]="Settings saved.", ["loginOk"]="Signed in successfully.", ["uploadOk"]="Resource submitted for moderator review.",
            ["sortHint"]="Online servers with the lowest ping are shown first.", ["joinNote"]="For now, Join copies the address and opens the launcher. Fully automatic Java joining needs a launcher bridge.",
            ["centralNote"]="Automatic discovery uses registered servers in the central directory. Scanning the entire internet for every server is not reliable or feasible.",
            ["category"]="Category", ["featured"]="Featured", ["searchLibrary"]="Search resources...", ["logout"]="Sign out", ["notConnected"]="Not configured",
            ["accountSubtitle"]="Create an account or sign in to submit resources.", ["dbSecurityNote"]="The central MySQL database is hosted by the project owner. The desktop app uses the HTTPS API and never embeds database credentials.",
            ["signedIn"]="Signed in:", ["enterCredentials"]="Enter email and password.", ["duplicateServer"]="This server is already in your list.", ["selectServer"]="Select a server first.",
            ["selectResource"]="Select a resource first.", ["serverSubmitted"]="Server submitted for central directory review.", ["directJoinFallback"]="Address copied. Open Minecraft Launcher and paste it in Multiplayer.",
            ["refreshFailed"]="Refresh failed.", ["footer"]="Minecraft Server Hub · Server directory and resource library"
        },
        ["tr"] = new()
        {
            ["dashboard"]="Panel", ["servers"]="Sunucu Listesi", ["library"]="Kaynak Kütüphanesi", ["settings"]="Ayarlar",
            ["dashboardSub"]="Sunucuları keşfet ve Minecraft kaynaklarına göz at", ["serversSub"]="Merkezi dizini kontrol et ve sunucuları ping değerine göre sırala",
            ["librarySub"]="Şemalar, kaynak paketleri, modlar ve mod paketleri", ["settingsSub"]="Dil, merkezi API ve hesap",
            ["refresh"]="Yenile", ["addServer"]="Sunucu ekle", ["join"]="Sunucuya katıl", ["search"]="Sunucu ara...",
            ["server"]="Sunucu", ["address"]="Adres", ["status"]="Durum", ["ping"]="Ping", ["players"]="Oyuncular", ["version"]="Sürüm",
            ["online"]="Çevrimiçi", ["offline"]="Çevrimdışı", ["notChecked"]="Kontrol edilmedi", ["totalServers"]="Toplam sunucu", ["onlineServers"]="Çevrimiçi sunucular",
            ["lowestPing"]="En düşük ping", ["directory"]="Merkezi dizin", ["localServers"]="Yerel sunucular", ["resources"]="Yayınlanan kaynaklar",
            ["addResource"]="Kaynak ekle", ["type"]="Tür", ["title"]="Başlık", ["description"]="Açıklama", ["author"]="Yazar", ["gameVersion"]="Oyun sürümü",
            ["schematic"]="Şema", ["resource_pack"]="Kaynak paketi", ["mod"]="Mod", ["modpack"]="Mod paketi", ["download"]="İndir",
            ["apiUrl"]="Merkezi API URL", ["interval"]="Sunucu kontrol aralığı (saniye)", ["email"]="E-posta", ["password"]="Şifre",
            ["login"]="Giriş yap", ["register"]="Kayıt ol", ["save"]="Ayarları kaydet", ["connected"]="Merkezi dizine bağlı", ["localMode"]="Yerel mod",
            ["apiHint"]="Çevrimiçi eşitleme için barındırma sunucunuzdaki API URL'sini girin.", ["noServers"]="Henüz sunucu yok. Yerel sunucu ekleyin veya merkezi API'yi yapılandırın.",
            ["noResources"]="Bu kategoride henüz kaynak yayımlanmadı.", ["ready"]="Hazır", ["checking"]="Sunucular kontrol ediliyor...", ["uploading"]="Kaynak yükleniyor...",
            ["name"]="Ad", ["host"]="Sunucu adresi", ["port"]="Port", ["cancel"]="İptal", ["chooseFile"]="Dosya seç", ["file"]="Dosya",
            ["loginNeeded"]="Kaynak göndermeden önce giriş yapın.", ["copyJoin"]="Sunucu adresi kopyalandı; Minecraft Launcher açılıyor.", ["apiUnavailable"]="Merkezi dizin kullanılamıyor; yerel sunucular gösteriliyor.",
            ["serverSaved"]="Yerel sunucu kaydedildi.", ["settingsSaved"]="Ayarlar kaydedildi.", ["loginOk"]="Giriş başarılı.", ["uploadOk"]="Kaynak moderatör incelemesine gönderildi.",
            ["sortHint"]="En düşük ping değerine sahip çevrimiçi sunucular ilk sırada gösterilir.", ["joinNote"]="Şimdilik Katıl düğmesi adresi kopyalar ve başlatıcıyı açar. Tam otomatik Java bağlantısı için başlatıcı köprüsü gerekir.",
            ["centralNote"]="Otomatik keşif, merkezi dizine kayıtlı sunucuları kullanır. Tüm interneti tarayarak bütün sunucuları bulmak güvenilir veya uygulanabilir değildir.",
            ["category"]="Kategori", ["featured"]="Öne çıkan", ["searchLibrary"]="Kaynak ara...", ["logout"]="Çıkış yap", ["notConnected"]="Yapılandırılmadı",
            ["accountSubtitle"]="Kaynak göndermek için hesap oluşturun veya giriş yapın.", ["dbSecurityNote"]="Merkezi MySQL veritabanı proje sahibinin sunucusunda barındırılır. Masaüstü uygulaması HTTPS API kullanır ve veritabanı kimlik bilgilerini uygulama içine koymaz.",
            ["signedIn"]="Giriş yapan:", ["enterCredentials"]="E-posta ve şifre girin.", ["duplicateServer"]="Bu sunucu zaten listenizde.", ["selectServer"]="Önce bir sunucu seçin.",
            ["selectResource"]="Önce bir kaynak seçin.", ["serverSubmitted"]="Sunucu merkezi dizin incelemesine gönderildi.", ["directJoinFallback"]="Adres kopyalandı. Minecraft Launcher'ı açın ve Multiplayer alanına yapıştırın.",
            ["refreshFailed"]="Yenileme başarısız.", ["footer"]="Minecraft Server Hub · Sunucu dizini ve kaynak kütüphanesi"
        }
    };

    public static string T(string key, string language)
        => Texts.TryGetValue(language, out var dict) && dict.TryGetValue(key, out var value)
            ? value
            : Texts["en"].GetValueOrDefault(key, key);

    public static string CategoryLabel(string type, string language) => T(type, language);
}
