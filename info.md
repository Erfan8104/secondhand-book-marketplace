# مستند تحلیل و طراحی تسک پازل تعاملی و تحلیل داده‌های Excel

## ۱. هدف پروژه

هدف، ساخت یک برنامه تحت وب است که در آن چند فایل Excel به‌عنوان منبع داده استفاده می‌شوند. هر فایل Excel نماینده یک جدول داده است. کاربر جدول‌ها را در رابط کاربری به شکل قطعات پازل مشاهده می‌کند و با قابلیت Drag & Drop آن‌ها را در یک محیط مشخص قرار می‌دهد.

پس از قرارگیری صحیح تمام قطعات موردنیاز، برنامه داده‌های جدول‌ها را برای پردازش به بک‌اند می‌فرستد. بک‌اند محاسبات موردنیاز را انجام می‌دهد و نتیجه را به شکل داده ساختاریافته به فرانت‌اند برمی‌گرداند تا در قالب نمودار به کاربر نمایش داده شود.

**نکته:** فرمول‌های واقعی محاسبات، رابطه بین جدول‌ها و قواعد تجاری هنوز باید از طرف شرکت مشخص شوند. تا پیش از دریافت این اطلاعات، نباید فرمول یا رابطه‌ای حدس زده شود.

---

## ۲. تصویر کلی جریان برنامه

1. فایل‌های Excel در محل تعیین‌شده نگهداری می‌شوند.
2. بک‌اند فایل‌ها را می‌خواند و اطلاعات و مشخصات جدول‌ها را در اختیار فرانت‌اند قرار می‌دهد.
3. فرانت‌اند هر جدول را به شکل یک قطعه پازل نمایش می‌دهد.
4. کاربر قطعات را با Drag & Drop به محیط پازل منتقل می‌کند.
5. برنامه جایگاه و اعتبار هر قطعه را بررسی می‌کند.
6. پس از تکمیل پازل، امکان اجرای تحلیل فعال می‌شود یا تحلیل به‌صورت خودکار آغاز می‌شود؛ این رفتار باید با نیاز شرکت هماهنگ شود.
7. شناسه جدول‌ها و تنظیمات لازم به بک‌اند ارسال می‌شود.
8. بک‌اند داده‌های Excel را اعتبارسنجی و محاسبات تجاری را اجرا می‌کند.
9. بک‌اند نتیجه را به شکل JSON برمی‌گرداند.
10. فرانت‌اند نتیجه را در نمودار مناسب نمایش می‌دهد.

---

## ۳. اجزای اصلی رابط کاربری

### ۳.۱. پنل قطعات پازل (Puzzle Pieces Panel)

این بخش فهرست جدول‌های در دسترس را نشان می‌دهد.

هر جدول باید به شکل یک کارت یا قطعه قابل جابه‌جایی نمایش داده شود و حداقل شامل این اطلاعات باشد:

- شناسه یکتا (id)
- عنوان جدول
- نام فایل Excel
- توضیح کوتاه، در صورت وجود
- آیکون یا نشان بصری
- وضعیت قطعه: در دسترس، در حال جابه‌جایی یا قرارگرفته در پازل

نمونه قطعات:

- جدول فروش
- جدول محصولات
- جدول انبار
- جدول هزینه‌ها

این نام‌ها صرفاً نمونه هستند و باید با نام واقعی فایل‌ها و جدول‌های شرکت جایگزین شوند.

### ۳.۲. محیط پازل (Puzzle Workspace / Puzzle Board)

این قسمت محل قرارگیری قطعات است.

محیط پازل می‌تواند شامل چند جایگاه (Drop Zone) باشد. هر جایگاه ممکن است به یک جدول مشخص اختصاص داشته باشد یا طبق قواعد کسب‌وکار تعریف شود.

رفتار مورد انتظار:

- کاربر بتواند قطعه را با ماوس یا روش مناسب دستگاه لمسی جابه‌جا کند.
- هنگام کشیدن قطعه، ظاهر آن تغییر کند تا کاربر متوجه حالت Drag شود.
- جایگاه‌های قابل‌قبول هنگام نزدیک‌شدن قطعه بازخورد بصری نشان دهند.
- پس از رها کردن قطعه در جایگاه معتبر، قطعه در آن محل قرار بگیرد و در صورت نیاز به محل خود Snap شود.
- قطعه اشتباه در جایگاه نامعتبر پذیرفته نشود و به محل قبلی برگردد.
- کاربر بتواند قطعه قرارگرفته را حذف کند و به پنل قطعات برگرداند؛ مگر اینکه قواعد محصول این امکان را ممنوع کنند.
- یک قطعه نباید هم‌زمان در چند جایگاه قرار بگیرد.
- تعداد قطعات قرارگرفته و تعداد کل قطعات موردنیاز نمایش داده شود.
- امکان Reset یا خالی‌کردن پازل در صورت نیاز وجود داشته باشد.

### ۳.۳. بخش نتیجه و نمودار (Analysis Results)

پس از اجرای موفق تحلیل:

- وضعیت بارگذاری نمایش داده شود.
- در صورت موفقیت، داده‌های دریافتی به نمودار تبدیل شوند.
- عنوان نمودار، محور‌ها، واحد اندازه‌گیری، راهنما (Legend) و برچسب داده‌ها مشخص باشند.
- نوع نمودار بر اساس ماهیت داده و نیاز کسب‌وکار انتخاب شود؛ مانند نمودار میله‌ای، خطی یا دایره‌ای.
- در صورت خطا، پیام قابل‌فهم نمایش داده شود.
- در صورت نبود داده، حالت Empty State نمایش داده شود.

---

## ۴. اصطلاحات فنی مورد استفاده

| اصطلاح             | معنی و کاربرد                      |
| ------------------ | ---------------------------------- |
| Puzzle Workspace   | محیط مونتاژ پازل                   |
| Puzzle Board       | صفحه یا تخته پازل                  |
| Draggable Piece    | قطعه قابل جابه‌جایی                |
| Drop Zone          | محدوده‌ای که قطعه در آن رها می‌شود |
| Drag and Drop      | کشیدن و رها کردن                   |
| Snap to Position   | چفت‌شدن قطعه در جایگاه             |
| Puzzle Completion  | تشخیص تکمیل پازل                   |
| Puzzle State       | وضعیت فعلی قطعات و جایگاه‌ها       |
| Data Processing    | پردازش داده‌ها                     |
| Data Validation    | اعتبارسنجی داده‌ها                 |
| Data Visualization | نمایش بصری داده‌ها                 |
| API Integration    | اتصال فرانت‌اند به API بک‌اند      |
| Loading State      | وضعیت در حال بارگذاری              |
| Empty State        | وضعیت بدون داده                    |
| Error State        | وضعیت بروز خطا                     |

**نکته طراحی:** لازم نیست قطعات حتماً شکل کلاسیک پازل با لبه‌های نامنظم داشته باشند. می‌توان از کارت‌های مستطیلی یا کاشی‌های شبکه‌ای استفاده کرد. انتخاب بین این دو به تجربه کاربری موردنظر شرکت بستگی دارد.

---

## ۵. معماری پیشنهادی

مسئولیت‌ها بهتر است از هم جدا باشند:

### Frontend

- دریافت فهرست جدول‌ها از API
- نمایش قطعات پازل
- مدیریت Drag & Drop
- مدیریت وضعیت قطعات و جایگاه‌ها
- تشخیص تکمیل پازل
- ارسال درخواست تحلیل به بک‌اند
- نمایش نتیجه در نمودار
- مدیریت حالت‌های Loading، Error و Empty

### Backend

- ارائه فهرست فایل‌ها و جدول‌های قابل استفاده
- خواندن فایل‌های Excel
- اعتبارسنجی ساختار و محتوای فایل‌ها
- بررسی شناسه جدول‌های ارسالی
- اجرای محاسبات و قواعد تجاری
- مدیریت خطاهای مربوط به فایل و داده
- بازگرداندن نتیجه ساختاریافته به فرانت‌اند

### Excel Files

- فایل‌های Excel منبع داده هستند.
- ساختار ستون‌ها، نوع داده‌ها و نام شیت‌ها باید مشخص باشد.
- بهتر است فایل‌ها مستقیماً از مرورگر خوانده نشوند؛ خواندن و پردازش اصلی در بک‌اند انجام شود.
- باید مشخص شود فایل‌ها ثابت هستند یا کاربران/کارمندان امکان بارگذاری نسخه جدید را دارند.

**اصل مهم:** محاسبات اصلی و قواعد تجاری باید در بک‌اند باشند، نه در کامپوننت‌های فرانت‌اند. فرانت‌اند مسئول تعامل و نمایش است.

---

## ۶. رفتار Drag & Drop به‌صورت دقیق

سناریوی نمونه:

1. برنامه فهرست جدول‌ها را از بک‌اند دریافت می‌کند.
2. برای هر جدول یک Puzzle Piece می‌سازد.
3. کاربر قطعه «جدول فروش» را انتخاب و جابه‌جا می‌کند.
4. هنگام Drag، قطعه کمی شفاف یا برجسته می‌شود.
5. جایگاه‌های معتبر با رنگ یا حاشیه مشخص می‌شوند.
6. کاربر قطعه را روی جایگاه موردنظر رها می‌کند.
7. برنامه بررسی می‌کند که آیا این قطعه برای این جایگاه معتبر است یا نه.
8. اگر معتبر بود، قطعه در جایگاه قرار می‌گیرد و وضعیت آن به Placed تغییر می‌کند.
9. اگر معتبر نبود، قطعه به موقعیت قبلی بازمی‌گردد و پیام مناسبی نمایش داده می‌شود.
10. پس از تکمیل تمام جایگاه‌های الزامی، وضعیت پازل به Completed تغییر می‌کند.

### قواعدی که باید پیاده‌سازی شوند

- هر قطعه شناسه یکتا داشته باشد.
- هر جایگاه شناسه یکتا داشته باشد.
- ارتباط مجاز قطعه و جایگاه از داده یا تنظیمات مشخص شود، نه از شرط‌های پراکنده و غیرقابل نگهداری.
- از قرارگیری تکراری یک قطعه جلوگیری شود.
- وضعیت پازل در یک محل مشخص مدیریت شود.
- با حذف یک قطعه، وضعیت تکمیل پازل دوباره محاسبه شود.
- اگر کاربر صفحه را Refresh کرد، باید مشخص شود که وضعیت پازل حفظ شود یا از ابتدا شروع شود.

### کتابخانه پیشنهادی

اگر پروژه با React پیاده‌سازی شده است، می‌توان کتابخانه `dnd-kit` را بررسی کرد. انتخاب نهایی باید با نسخه React، ساختار پروژه و نیازهای Drag & Drop سازگار باشد.

---

## ۷. مدل داده پیشنهادی برای فرانت‌اند

نمونه مفهومی یک جدول:

```ts
type ExcelTable = {
  id: string;
  title: string;
  fileName: string;
  description?: string;
};
```

نمونه مفهومی یک جایگاه:

```ts
type PuzzleSlot = {
  id: string;
  acceptedTableId: string;
  placedTableId: string | null;
};
```

نمونه مفهومی وضعیت پازل:

```ts
type PuzzleState = {
  pieces: ExcelTable[];
  slots: PuzzleSlot[];
  isCompleted: boolean;
};
```

این مدل صرفاً نمونه اولیه است. اگر هر جایگاه بتواند چند جدول بپذیرد یا ترتیب و ارتباط پیچیده‌تری وجود داشته باشد، مدل باید متناسب با قواعد واقعی تغییر کند.

---

## ۸. ارتباط فرانت‌اند و بک‌اند

نمونه APIهای پیشنهادی؛ مسیرها و ساختار نهایی باید با بک‌اند موجود هماهنگ شوند.

### دریافت جدول‌های در دسترس

```http
GET /api/tables
```

نمونه پاسخ:

```json
{
  "tables": [
    {
      "id": "sales",
      "title": "Sales Table",
      "fileName": "sales.xlsx"
    },
    {
      "id": "products",
      "title": "Products Table",
      "fileName": "products.xlsx"
    }
  ]
}
```

### ارسال درخواست تحلیل

```http
POST /api/analysis
Content-Type: application/json
```

نمونه درخواست:

```json
{
  "tableIds": ["sales", "products"],
  "configuration": {
    "puzzleId": "example-puzzle"
  }
}
```

نمونه پاسخ فرضی:

```json
{
  "success": true,
  "chart": {
    "type": "bar",
    "title": "Sales Analysis",
    "xAxisLabel": "Product",
    "yAxisLabel": "Sales",
    "series": [
      {
        "name": "Sales",
        "data": [
          {
            "label": "Product A",
            "value": 120
          },
          {
            "label": "Product B",
            "value": 180
          }
        ]
      }
    ]
  }
}
```

این JSONها فقط نمونه قرارداد API هستند؛ ساختار نهایی باید بر اساس خروجی واقعی محاسبات و توافق با تیم بک‌اند طراحی شود.

---

## ۹. مراحل پیشنهادی توسعه

برای کاهش ریسک، پروژه را یک‌باره نساز. به‌ترتیب زیر پیش برو:

### مرحله ۱: شناخت نیازمندی‌ها

- دریافت فایل‌های نمونه Excel
- بررسی نام شیت‌ها و ستون‌ها
- مشخص‌کردن تعداد جدول‌ها
- مشخص‌کردن ارتباط جدول‌ها
- مشخص‌کردن جایگاه صحیح هر قطعه
- دریافت فرمول‌های محاسباتی از مسئول پروژه
- مشخص‌کردن نمودارهای خروجی مورد انتظار

### مرحله ۲: طراحی رابط پازل با داده آزمایشی

- ساخت پنل قطعات
- ساخت Puzzle Workspace
- ساخت Drop Zoneها
- پیاده‌سازی Drag & Drop
- پیاده‌سازی اعتبارسنجی جایگاه
- پیاده‌سازی حذف و بازگرداندن قطعه
- نمایش درصد یا تعداد پیشرفت

در این مرحله هنوز لازم نیست Excel یا API واقعی متصل باشد.

### مرحله ۳: تکمیل منطق پازل

- جلوگیری از قطعه تکراری
- بررسی جایگاه معتبر
- تشخیص تکمیل پازل
- مدیریت Reset
- بررسی حالت‌های خطا و تجربه کاربری

### مرحله ۴: اتصال به بک‌اند و Excel

- دریافت فهرست جدول‌ها از API
- نمایش اطلاعات واقعی جدول‌ها
- مدیریت خطاهای API
- بررسی اینکه بک‌اند فایل‌ها را درست می‌خواند
- تست داده‌های ناقص یا نامعتبر

### مرحله ۵: پیاده‌سازی محاسبات

- ارسال شناسه جدول‌های انتخاب‌شده
- ارسال تنظیمات لازم
- اجرای محاسبات در بک‌اند
- بررسی صحت خروجی با داده‌های نمونه و نتایج مورد انتظار

### مرحله ۶: نمایش نمودار

- انتخاب کتابخانه نمودارسازی مناسب
- تبدیل پاسخ API به فرمت موردنیاز نمودار
- نمایش عنوان، محورها و واحدها
- مدیریت Loading، Error و Empty State

### مرحله ۷: تست و آماده‌سازی

- تست Drag & Drop با ماوس
- تست در اندازه‌های مختلف صفحه
- تست قطعه اشتباه
- تست قطعه تکراری
- تست حذف قطعه
- تست تکمیل پازل
- تست خطای API
- تست فایل Excel نامعتبر
- بررسی صحت محاسبات
- نوشتن README و مستندات اجرا

---

## ۱۰. پرسش‌هایی که باید از مدیر یا تحلیلگر پروژه بپرسم

### درباره فایل‌های Excel

1. چند فایل Excel باید در سیستم وجود داشته باشد؟
2. آیا هر فایل فقط یک شیت دارد یا چند شیت؟
3. آیا ساختار ستون‌ها در همه فایل‌ها ثابت است؟
4. فایل‌ها ثابت هستند یا ممکن است به‌روزرسانی شوند؟
5. چه کسی فایل‌ها را مدیریت یا جایگزین می‌کند؟
6. آیا نمونه واقعی و قابل استفاده از فایل‌ها در اختیار ما قرار می‌گیرد؟

### درباره پازل

1. قطعات باید شکل واقعی پازل داشته باشند یا کارت‌های مستطیلی کافی هستند؟
2. هر قطعه جایگاه مشخصی دارد؟
3. آیا ترتیب قرارگیری قطعات مهم است؟
4. آیا بعضی جدول‌ها اختیاری هستند؟
5. آیا یک جدول می‌تواند در چند جایگاه استفاده شود؟
6. آیا کاربر باید بتواند قطعه را از پازل خارج کند؟
7. آیا پازل از قبل طراحی شده است یا کاربر باید آزادانه قطعات را کنار هم قرار دهد؟
8. تکمیل پازل باید خودکار تشخیص داده شود؟

### درباره محاسبات

1. دقیقاً چه محاسباتی باید انجام شوند؟
2. فرمول هر محاسبه چیست؟
3. کدام ستون‌های کدام جدول‌ها در محاسبات استفاده می‌شوند؟
4. آیا برای محاسبات نیاز به Join یا ارتباط بین جدول‌ها وجود دارد؟
5. خروجی مورد انتظار برای هر سناریو چیست؟
6. آیا محاسبات باید فقط پس از تکمیل پازل انجام شوند؟

### درباره نمودار

1. چه نوع نمودارهایی مورد نیاز هستند؟
2. آیا نوع نمودار ثابت است یا بر اساس داده تغییر می‌کند؟
3. چه شاخص‌ها و واحدهایی باید نمایش داده شوند؟
4. آیا کاربر باید بتواند بازه زمانی یا فیلترها را تغییر دهد؟
5. آیا خروجی باید قابل دانلود یا چاپ باشد؟

### درباره فناوری و استقرار

1. بک‌اند و فرانت‌اند فعلی با چه فناوری‌هایی نوشته شده‌اند؟
2. آیا API یا معماری موجودی وجود دارد که باید از آن پیروی کنیم؟
3. فایل‌های Excel در سرور نگهداری می‌شوند یا فضای اشتراکی سازمان؟
4. آیا احراز هویت و سطح دسترسی برای کاربران لازم است؟
5. برنامه در محیط داخلی شرکت اجرا می‌شود یا روی سرور عمومی؟

---

## ۱۱. پرامپت آماده برای Claude یا سایر دستیارهای برنامه‌نویسی

متن زیر را می‌توان پس از قرار دادن پروژه در اختیار دستیار برنامه‌نویسی، به آن داد.

---

# ROLE: Senior Full-Stack Engineer and UI/UX Designer

I am developing an interactive Excel-based data analysis application.

Your responsibility is to help me understand, design, and implement this project professionally.

## Project Concept

The application uses multiple Excel files as data sources. Each Excel file represents a data table.

The frontend displays each available table as a draggable puzzle piece.

Users drag these pieces into a designated puzzle workspace. Once all required pieces have been placed in their correct positions, the application sends the selected table identifiers and configuration to the backend.

The backend reads and validates the Excel data, performs business calculations, and returns structured JSON results.

The frontend visualizes the results using charts.

## 1. Inspect the Existing Project

Before changing anything:

- Inspect the existing repository structure.
- Identify the frontend and backend technologies.
- Identify existing dependencies and conventions.
- Review existing API endpoints and data models.
- Do not replace technologies without a clear reason.
- Do not delete or overwrite existing work unnecessarily.

## 2. Puzzle Interface

Build a modular puzzle interface with:

- A panel containing available Excel table pieces.
- A dedicated puzzle workspace.
- Individual draggable pieces.
- Defined drop zones.
- Visual feedback while dragging.
- Validation of allowed piece-to-slot combinations.
- Snap-to-position behavior after a valid drop.
- Prevention of duplicate placement.
- Ability to remove a placed piece and return it to the available panel.
- Puzzle completion detection.
- Progress indicator.
- Reset functionality.

The puzzle should be responsive and usable on different screen sizes.

Do not assume that pieces must have traditional jigsaw shapes. Propose the most suitable visual approach and explain the trade-offs.

If the frontend uses React, evaluate a suitable drag-and-drop library such as dnd-kit.

## 3. Excel and Backend Integration

The frontend must retrieve the available tables dynamically from the backend.

The backend must be responsible for:

- Reading Excel files.
- Validating file structure and data.
- Identifying available tables.
- Performing business calculations.
- Returning structured JSON results.
- Handling invalid files and processing errors.

Do not hardcode the Excel table list in the frontend.

Do not implement business calculations in the frontend.

## 4. Data Visualization

After successful processing:

- Display the results using an appropriate chart.
- Include meaningful labels, titles, units, and legends.
- Support loading, error, and empty states.
- Keep chart components separate from puzzle components.

## 5. Architecture

Keep these responsibilities modular:

- Puzzle page
- Puzzle pieces panel
- Draggable piece
- Drop zone
- Puzzle workspace
- Puzzle state management
- API service
- Excel table models
- Analysis service
- Chart components

Avoid unnecessary complexity and follow the existing project architecture.

## 6. Important Business Requirements

Do not invent:

- Excel column names.
- Relationships between tables.
- Puzzle placement rules.
- Business formulas.
- Expected analysis results.
- Chart requirements.

If information is missing, ask specific questions.

Use mock data only when clearly marked as mock data.

## 7. Development Process

Work incrementally.

Before implementing:

1. Explain your understanding of the requirements.
2. Inspect the repository.
3. Propose the architecture.
4. Propose the puzzle UI layout.
5. Explain the drag-and-drop logic.
6. Explain the API contract.
7. Identify missing requirements.

Then implement one stage at a time.

After each stage:

- Explain the files created or modified.
- Explain important technical decisions.
- Provide commands to run and test the application.
- Identify known limitations.

Do not claim that a feature works unless it has actually been implemented and tested.

The final result must be maintainable, modular, and suitable for a real company project.

---

## ۱۲. توصیه‌های مهم برای انجام تسک

- ابتدا نیازمندی‌های واقعی را از مدیر پروژه بگیر؛ مخصوصاً فرمول‌های محاسباتی و نحوه ارتباط جدول‌ها.
- قبل از پیاده‌سازی کامل، یک Prototype کوچک از پازل بساز و رفتار آن را تأیید کن.
- از داده آزمایشی برای توسعه رابط کاربری استفاده کن، اما داده آزمایشی را با داده واقعی اشتباه نگیر.
- منطق Drag & Drop را از منطق پردازش Excel جدا نگه دار.
- محاسبات تجاری را به بک‌اند بسپار.
- برای هر مرحله تست بنویس یا حداقل سناریوهای تست مشخص داشته باش.
- قبل از Commit کردن، اطلاعات محرمانه شرکت، فایل‌های واقعی Excel، رمزها، توکن‌ها، اطلاعات مشتریان و داده‌های داخلی را از مخزن GitHub حذف کن.
- اگر مخزن GitHub عمومی است، فقط کد و داده‌های نمونه غیرمحرمانه را در آن قرار بده. برای پروژه واقعی شرکت، ابتدا سیاست امنیتی و مجوز انتشار کد را بررسی کن. ممکن است استفاده از مخزن خصوصی سازمانی الزامی باشد.

## ۱۳. واژه‌نامه کوتاه

- Excel: فایل صفحه‌گسترده و منبع داده
- Backend: بخش سرور و پردازش داده
- Frontend: رابط کاربری
- API: مسیر ارتباط فرانت‌اند و بک‌اند
- JSON: قالب تبادل داده
- Drag: کشیدن قطعه
- Drop: رها کردن قطعه
- Drop Zone: محدوده مجاز قرارگیری
- Snap: چفت‌شدن قطعه در جایگاه
- State: وضعیت فعلی رابط و پازل
- Validation: اعتبارسنجی
- Chart: نمودار
- Prototype: نمونه اولیه برای بررسی ایده
- Modular Architecture: معماری ماژولار

---

**هدف نهایی:** ساخت یک سیستم قابل‌اعتماد که کاربر بتواند جدول‌های Excel را به شکل قطعات پازل در کنار هم قرار دهد، سیستم تکمیل صحیح پازل را تشخیص دهد، داده‌ها در بک‌اند پردازش شوند و نتیجه محاسبات به‌صورت نمودار واضح و قابل‌فهم نمایش داده شود.
