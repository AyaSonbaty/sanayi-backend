# Sanayi.Admin — لوحة الإدارة (ويب)

مشروع ASP.NET Core 8 MVC منفصل بيكلّم **نفس الـ API** (`/api/v1`) زي ما تطبيق Flutter بيعمل.
مفيش أي تعديل على الـ backend أو التطبيق أو الـ APK.

## التركيب

من مجلد `sanayi-backend`:

1. لو كنتي عملتي `dotnet new mvc` قبل كده، امسحي مجلد `src\Sanayi.Admin` بالكامل.
2. فكّي الـ zip جوه `src\` بحيث يبقى الملف موجود في `src\Sanayi.Admin\Sanayi.Admin.csproj`.
3. ضيفيه للـ solution (لو لسه):

```
dotnet sln add src/Sanayi.Admin/Sanayi.Admin.csproj
dotnet build src/Sanayi.Admin
```

## التشغيل (تيرمينالين)

التيرمينال 1 — الـ API زي ما بتشغليه دايمًا:

```
dotnet run --project src/Sanayi.Api --launch-profile http --urls "http://0.0.0.0:5000"
```

التيرمينال 2 — لوحة الإدارة:

```
dotnet run --project src/Sanayi.Admin
```

افتحي http://localhost:5100 وادخلي بـ `admin@sanayi.app`.
كلمة المرور هي نفس كلمة الـ seed. لو نسيتيها:

```
dotnet user-secrets list --project src/Sanayi.Api
```

لو الـ API على عنوان تاني غير `http://localhost:5000` غيّريه في `appsettings.json` تحت `Api:BaseUrl`.

## الصفحات

| الصفحة | بتعمل إيه |
|---|---|
| لوحة التحكم | عدّادات (قيد المراجعة، موثّقون، تصنيفات نشطة، حجوزات الشهر، بلاغات) + آخر الطلبات |
| طلبات التوثيق | طابور بثلاث تبويبات وبحث بالاسم، وفتح ملف الصنايعي |
| ملف الصنايعي | بياناته + معاينة المستندات + توثيق / طلب تعديل (على مستندات محددة) / رفض بسبب |
| التصنيفات | إضافة وتعديل وتفعيل/تعطيل (الأساسي أيقونته ثابتة) |
| البلاغات | قائمة البلاغات + إيقاف حساب المُبلَّغ عنه أو إعادة تفعيله |

## ملاحظات أمان (تنفعك في المناقشة)

- التوكن محفوظ داخل كوكي مشفّرة `HttpOnly` على السيرفر، وجافاسكربت الصفحة مش بتشوفه.
- لو الـ access token (15 دقيقة) خلص، اللوحة بتجدّده تلقائيًا بالـ refresh token مرة واحدة، ولو فشل بترجعك لصفحة الدخول.
- المستندات بتتفتح عن طريق السيرفر (الـ API محتاج Bearer)، وبتتعرض inline للصور و PDF فقط وأي نوع تاني تنزيل.
- كل POST عليه حماية antiforgery.
- الصلاحيات الحقيقية عند الـ API (`Authorize(Roles="Admin")`)، واللوحة مجرد عميل.
- رسائل الأخطاء بالعربي عند اللوحة لأن الـ API بيرجّع كودات ثابتة بس (`verification_invalid_state` مثلًا).

## الملفات

```
Program.cs                 إعداد الدخول بالكوكي + HttpClient للـ API
Services/ApiClient.cs      كل نداءات الـ API + Bearer + refresh تلقائي
Services/ErrorMessages.cs  ترجمة كودات الأخطاء لعربي
Controllers/               Account, Home, Verification, Categories, Reports
Models/                    DTOs مطابقة للـ swagger + ViewModels + Ui (ألوان وأسماء الحالات)
Views/                     صفحات RTL بنفس ألوان التطبيق (#4A5C21)
wwwroot/lib                Bootstrap RTL + Icons + خط Cairo محليًا (بيشتغل من غير إنترنت)
```
