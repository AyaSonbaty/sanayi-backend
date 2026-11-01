# صنايعي: الباك إند (المرحلة 0)

ASP.NET Core 8 + EF Core + SQL Server (LocalDB). المرحلة دي بتجهّز الأساس بس: الـ solution، 14 جدول، بيانات البداية، Swagger، و`/api/v1/health`. التسجيل والدخول وإرسال الإيميل (كود التأكيد من 6 أرقام) بييجوا في المرحلة 1.

## الهيكل

| المشروع | وظيفته |
|---|---|
| `Sanayi.Domain` | الكيانات (Users, Bookings, ...) والـ enums. مفيش فيه أي مكتبات |
| `Sanayi.Application` | القواعد النقية: تطبيع الإيميل ورقم الموبايل، كود الـ 6 أرقام (OTP)، أكواد الأخطاء، الـ interfaces |
| `Sanayi.Infrastructure` | الداتابيز: DbContext، إعدادات الجداول، الـ seed |
| `Sanayi.Api` | الـ Web API: Program، Swagger، الـ controllers |

## المطلوب تثبيته (مرة واحدة)

1. **.NET 8 SDK**. اتأكدي: `dotnet --version` لازم تبدأ بـ 8
2. **SQL Server LocalDB**. بيجي مع Visual Studio (workload: ASP.NET and web development). اتأكدي: `sqllocaldb info` لازم يطلّع `MSSQLLocalDB`
3. **أداة EF**: `dotnet tool install --global dotnet-ef --version 8.0.11`

## التشغيل خطوة بخطوة

افتحي PowerShell جوه فولدر المشروع (اللي فيه `Sanayi.sln`). يفضّل متكونش جوه فولدر OneDrive.

**1) البناء**
```
dotnet build
```
المفروض يظهر `Build succeeded`. لو ظهر أي خطأ، ابعتيلي نصّه كامل.

**2) كلمات المرور (بتتحفظ على جهازك بس، مش في الكود)**
```
cd src\Sanayi.Api
dotnet user-secrets set "Seed:AdminPassword" "YourAdminPass1"
dotnet user-secrets set "Seed:DemoPassword" "YourDemoPass1"
cd ..\..
```
غيّري الكلمتين لكلمات من اختيارك (إنجليزي، 8 حروف أو أكتر وفيها حرف ورقم). الأولى للأدمن (`admin@sanayi.app`)، والتانية لكل الحسابات التجريبية.

**3) إنشاء الـ migration (مرة واحدة)**
```
dotnet ef migrations add InitialCreate --project src/Sanayi.Infrastructure --startup-project src/Sanayi.Api --output-dir Persistence/Migrations
```
هيتكوّن فولدر `Persistence/Migrations` جوه `Sanayi.Infrastructure`. ده الكود اللي بينشئ الجداول.

**4) التشغيل**
```
dotnet run --project src/Sanayi.Api
```
أول مرة هينشئ الداتابيز `SanayiDev` ويملاها. هتشوفي في الـ log:
- `Seeded 8 categories` و`Seeded 12 areas`
- `Seeded admin account admin@sanayi.app`
- `Demo accounts created ...` مع إيميلاتهم

لو Windows سأل عن الـ Firewall اضغطي Allow على الشبكات الخاصة (لازم عشان الموبايل الحقيقي يوصل بعدين).

**5) التأكد**
- المتصفح هيفتح على `http://localhost:5000/swagger`
- جرّبي `GET /api/v1/health`. المفروض يرجّع `"status": "ok"` و`"database": "up"`
- في Visual Studio: View > SQL Server Object Explorer > `(localdb)\MSSQLLocalDB` > Databases > `SanayiDev` > Tables. المفروض 14 جدول + `__EFMigrationsHistory`

## الحسابات التجريبية

| الدور | الدخول (إيميل) | ملاحظة |
|---|---|---|
| أدمن | `admin@sanayi.app` | كلمة مرور الأدمن اللي حطيتيها (بيشتغل من المرحلة 1) |
| عميل | `ahmed.hassan@sanayi.test` (أحمد حسن) | |
| صنايعي موثّق | `mahmoud.elshimy@sanayi.test` (محمود الشيمي) | سباكة وصيانة أجهزة، يبدأ من 150 ج.م |
| صنايعي تحت المراجعة | `khaled.abdelrahman@sanayi.test` (خالد عبد الرحمن) | كهرباء |

كلمة مرور الثلاثة الأخيرين = `Seed:DemoPassword`. الحسابات التجريبية إيميلها متأكد جاهز، فمش بتحتاج كود. الدومين `.test` محجوز ومستحيل يوصّل إيميل لحد حقيقي. حسابك الحقيقي هتسجّليه من التطبيق بإيميلك وهيوصلك الكود (المرحلة 1).

## ملاحظات

- الـ seed بيشتغل في بيئة Development بس، وكل جزء فيه بيشتغل لو بياناته ناقصة (آمن لو شغّلتي التطبيق تاني).
- حجوزات تجريبية بكل الحالات وتقييمات هتتضاف في المرحلة 3 مع كود الحجز نفسه.
- ممنوع تحطي كلمات مرور أو مفاتيح في `appsettings*.json` أو ترفعيها على Git. استخدمي `user-secrets`.
- لو حذفتي الداتابيز وعاوزة تبدئي من الأول: `dotnet ef database drop --project src/Sanayi.Infrastructure --startup-project src/Sanayi.Api` وبعدين شغّلي التطبيق تاني.
