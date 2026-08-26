# MyBank — سامانه بانکداری دیجیتال

یک پروژه Full‑Stack آموزشی با ASP.NET Core، Entity Framework Core و SQLite برای مدیریت حساب‌ها و عملیات بانکی در یک وب‌اپ قابل‌ارائه.

## نمای کلی

| حالت روشن | حالت تاریک |
|---|---|
| ![صفحه اصلی بانک من در حالت روشن](docs/screenshots/home-light.png) | ![صفحه اصلی بانک من در حالت تاریک](docs/screenshots/home-dark.png) |

## رابط دو‌زبانه فارسی و انگلیسی

زبان رابط از هدر قابل تغییر است و انتخاب کاربر همراه با جهت کامل `RTL/LTR` ذخیره می‌شود. نشان پولی جدید نیز در هر دو زبان و هر دو تم ثابت باقی می‌ماند.

| English — Light | English — Dark |
|---|---|
| ![English MyBank landing page in light mode](docs/screenshots/home-english-light.png) | ![English MyBank landing page in dark mode](docs/screenshots/home-english-dark.png) |

| ورود انگلیسی در حالت تاریک | داشبورد کامل انگلیسی |
|---|---|
| ![English login form in dark mode](docs/screenshots/login-english-dark.png) | ![English digital banking dashboard](docs/screenshots/dashboard-english.png) |

### فرم انتقال وجه انگلیسی

![English account transfer form with dynamic translated content](docs/screenshots/dashboard-transfer-english.png)

### تعامل و انیمیشن کارت خدمات

![حالت هاور و انیمیشن کارت خدمات بانکی](docs/screenshots/feature-hover-animation.png)

> این پروژه برای آموزش و نمونه‌کار ساخته شده و برای نگهداری پول واقعی یا استفاده production آماده نیست.

## تجربه کاربری

### ورود و ساخت حساب کاربری

| ورود به حساب | ثبت‌نام کاربر جدید |
|---|---|
| ![فرم ورود به بانک من](docs/screenshots/login.png) | ![فرم ثبت‌نام بانک من](docs/screenshots/register.png) |

### ورود در حالت تاریک و انیمیشن فعال

![فرم ورود دارک با اطلاعات حساب دمو و انیمیشن دستگاه پرداخت](docs/screenshots/login-dark-demo.png)

### داشبورد یکپارچه

![نمای کلی داشبورد بانک من](docs/screenshots/dashboard-overview.png)

| فرم انتقال وجه در داشبورد | جزئیات کامل حساب |
|---|---|
| ![فرم انتقال وجه در داشبورد](docs/screenshots/dashboard-transfer-form.png) | ![صفحه جزئیات حساب بانکی](docs/screenshots/account-details.png) |

### خدمات بانکی

| انتقال وجه | مدیریت چک |
|---|---|
| ![صفحه انتقال وجه](docs/screenshots/transfer-service.png) | ![صفحه مدیریت چک](docs/screenshots/cheque-service.png) |

| وام و اقساط | گزارش تراکنش‌ها |
|---|---|
| ![صفحه وام و اقساط](docs/screenshots/loan-service.png) | ![صفحه گزارش تراکنش‌ها](docs/screenshots/transaction-report.png) |

## امکانات

- ثبت‌نام و ورود با Cookie Authentication
- هش رمز عبور با PBKDF2 و مقایسه constant-time
- چهار نوع حساب: جاری، قرض‌الحسنه، سپرده کوتاه‌مدت و بلندمدت
- واریز، برداشت و انتقال حساب‌به‌حساب
- صدور کارت ۱۶ رقمی یکتا و انتقال کارت‌به‌کارت
- درخواست دسته‌چک، صدور چک و تسویه آن
- درخواست وام، محاسبه اقساط و بازپرداخت
- ثبت تاریخچه تراکنش‌ها با شماره پیگیری یکتا
- تراکنش‌های اتمیک دیتابیس برای جابه‌جایی پول
- API مبتنی بر JSON با کنترل مالکیت حساب
- محافظت CSRF روی تمام عملیات تغییردهنده
- انتخاب زبان فارسی و انگلیسی با ذخیره تنظیم کاربر و پشتیبانی کامل RTL/LTR
- داشبورد دو‌زبانه، RTL/LTR و کاملاً Responsive
- داده دمو برای مشاهده سریع پروژه

## تکنولوژی‌ها

| بخش | تکنولوژی |
|---|---|
| Backend | ASP.NET Core MVC / Web API (.NET 10) |
| Database | SQLite + Entity Framework Core 10 |
| Authentication | Secure Cookie + Data Protection |
| Frontend | Razor Views + Vanilla JavaScript + CSS |
| UI | Responsive RTL، بدون وابستگی به UI Framework |

## ساختار پروژه

```text
Project/
├── MyBank.Web/              # سامانه Full-Stack
│   ├── Contracts/           # DTOها و مدل درخواست/پاسخ
│   ├── Controllers/
│   │   └── Api/             # REST endpoints
│   ├── Data/                # DbContext و داده اولیه
│   ├── Domain/              # موجودیت‌ها و enumها
│   ├── Services/            # قوانین و عملیات بانکی
│   ├── Views/               # صفحات Razor
│   └── wwwroot/             # CSS، JavaScript و assets
├── scripts/                 # smoke test قابل اجرا
└── MyBank.slnx
```

## اجرای پروژه

پیش‌نیاز: [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)

```powershell
cd Project
dotnet restore MyBank.slnx
dotnet run --project MyBank.Web
```

سپس آدرس زیر را باز کنید:

```text
http://localhost:5184
```

دیتابیس در اولین اجرا به‌صورت خودکار داخل `MyBank.Web/App_Data` ساخته و seed می‌شود.

## حساب دمو

```text
Email:    demo@mybank.local
Password: Demo1234
```

## APIهای اصلی

| Method | Endpoint | کاربرد |
|---|---|---|
| GET | `/api/dashboard` | اطلاعات کامل داشبورد |
| POST | `/api/accounts` | افتتاح حساب |
| POST | `/api/accounts/deposit` | واریز |
| POST | `/api/accounts/withdraw` | برداشت |
| POST | `/api/accounts/transfer` | انتقال حسابی |
| POST | `/api/accounts/card-transfer` | کارت‌به‌کارت |
| POST | `/api/accounts/card` | صدور کارت |
| POST | `/api/cheques/book` | درخواست دسته‌چک |
| POST | `/api/cheques/write` | صدور چک |
| POST | `/api/cheques/clear` | تسویه چک |
| POST | `/api/loans` | درخواست وام |
| POST | `/api/loans/pay` | پرداخت قسط |

تمام endpointهای بانکی نیازمند Cookie احراز هویت هستند. درخواست‌های `POST` علاوه بر Cookie باید هدر `X-CSRF-TOKEN` داشته باشند؛ فرانت‌اند این مقدار را خودکار ارسال می‌کند.

## تست سریع

در یک ترمینال پروژه را اجرا کنید و سپس:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/smoke-test.ps1
```

اسکریپت صفحه اصلی، ورود، نشست کاربری، داشبورد و API را بررسی می‌کند و داده بانکی را تغییر نمی‌دهد.

برای بررسی build و آسیب‌پذیری وابستگی‌ها:

```powershell
dotnet build MyBank.slnx
dotnet list MyBank.Web package --vulnerable --include-transitive
```

## قوانین تجاری پیاده‌سازی‌شده

- هر کاربر فقط یک حساب جاری می‌تواند داشته باشد.
- هیچ برداشت، انتقال، تسویه چک یا پرداخت قسطی بیش از موجودی انجام نمی‌شود.
- کارت فقط برای حساب جاری یا قرض‌الحسنه صادر می‌شود.
- شماره حساب، شماره کارت، سریال چک و شماره پیگیری یکتا هستند.
- هر حساب حداکثر ۱۰ برگ چک استفاده‌نشده دارد.
- وام فقط روی حساب قرض‌الحسنه، با ۳ تا ۳۶ قسط و یک وام فعال هم‌زمان ارائه می‌شود.
- جابه‌جایی‌های چندمرحله‌ای پول داخل Database Transaction انجام می‌شوند.

## نکات توسعه Production

پیش از استفاده واقعی باید Identity/KYC، سطح دسترسی کارمند و مدیر، audit log تغییرناپذیر، migrationهای نسخه‌بندی‌شده، محدودسازی نرخ، مدیریت secrets، HTTPS اجباری، تست‌های خودکار گسترده و یک دیتابیس production مانند PostgreSQL یا SQL Server اضافه شوند. همچنین seed حساب دمو باید حذف شود.
