<p align="center"><img src="docs/screens/hero.png" alt="FocusLock" width="100%"></p>

<div dir="rtl">

# FocusLock

برنامج مجاني ومفتوح المصدر لويندوز يساعدك تذاكر بدون تشتت. تختار التطبيقات والمواقع اللي تشتتك مثل الألعاب ويوتيوب ومواقع التواصل، وتحدد مدة الجلسة، والبرنامج يقفلها لين يخلص الوقت. ما تقدر توقف الجلسة إلا بالرمز السري اللي حطيته، وفي الوضع الصارم ما توقفها إلا بمفتاح الاستعادة.

البرنامج يشتغل على ويندوز 11 نسخة 64-bit فقط (الإصدار 22000 أو أحدث)، والمثبّت يرفض أي نظام أقدم. ما يشتغل على ويندوز 10 ولا ماك ولا لينكس ولا الجوال ولا أجهزة ARM، لأن الحماية مبنية على أجزاء موجودة في ويندوز بس: خدمة النظام، وجدار ويندوز الناري (WFP)، وملف hosts، والتحقق من توقيع البرامج.

<table>
<tr>
<td width="50%"><img src="docs/screens/ar-dark-dashboard.png" alt="الرئيسية بالمظهر الداكن"><br><sub>الرئيسية بالمظهر الداكن</sub></td>
<td width="50%"><img src="docs/screens/ar-light-dashboard.png" alt="الرئيسية بالمظهر الفاتح"><br><sub>الرئيسية بالمظهر الفاتح</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screens/ar-dark-session.png" alt="بدء جلسة تركيز"><br><sub>بدء جلسة تركيز</sub></td>
<td width="50%"><img src="docs/screens/ar-dark-stats.png" alt="الإحصاءات"><br><sub>الإحصاءات</sub></td>
</tr>
</table>

## كيف يشتغل

البرنامج من ثلاث أجزاء:

| الجزء | وظيفته |
|---|---|
| الواجهة | تختار منها القوائم والمدة وتبدأ الجلسة وتتابع الوقت الباقي. |
| خدمة FocusLockService | تشتغل في الخلفية بصلاحيات النظام وتطبّق الحظر: تقفل التطبيقات المحظورة، وتحظر المواقع في ملف hosts، وتحظر عناوين IP عبر جدار ويندوز الناري. |
| إضافة Chrome وEdge | تحظر المواقع داخل المتصفح حتى في التصفح الخاص، وتسمح بروابط المحاضرات اللي تحددها. |

إغلاق نافذة البرنامج ما يوقف الجلسة. الخدمة تكمل شغلها، والمؤقت يكمل حتى لو أعدت تشغيل الجهاز.

## المميزات

- حظر التطبيقات: تختار من البرامج المثبتة في جهازك أو تحدد ملف EXE بنفسك. التطبيق اللي تفتحه أثناء الجلسة ينقفل فورًا، والمفتوح قبلها ياخذ 15 ثانية عشان تحفظ شغلك.
- حظر المواقع: تكتب النطاق مثل youtube.com وينحظر هو ونطاقاته الفرعية في كل المتصفحات.
- قائمة السماح: تسمح برابط محاضرة معيّن أو تطبيق دراسي حتى لو موقعه محظور.
- البدء السريع: من الصفحة الرئيسية تختار 25 دقيقة أو 50 دقيقة أو ساعة ونص أو ساعتين أو 3 ساعات وتبدأ.
- الوضع الصارم: ما يوقف الجلسة إلا مفتاح الاستعادة.
- القوالب والجدولة: تحفظ إعدادات جلستك كقالب، أو تجدول جلسة تبدأ بنفسها في وقت محدد.
- الإحصاءات: عدد الجلسات اللي كملتها والجلسات اللي أوقفتها مبكرًا.
- عربي وإنجليزي، ومظهر فاتح وداكن. التصميم مستوحى من السدو النجدي، والشريط اللي تحت المؤقت يكتمل نسجه مع تقدم الجلسة.
- بدون حساب ولا إنترنت ولا إعلانات. كل شي يتخزن في جهازك.

## المتطلبات

- ويندوز 11 نسخة 64-bit، الإصدار 22000 أو أحدث.
- حساب فيه صلاحية مسؤول (Administrator) وقت التثبيت فقط.
- متصفح Chrome أو Edge لحظر المواقع داخل المتصفح. هذا اختياري لكنه أفضل.
- ما تحتاج تثبت .NET، لأن المثبّت فيه كل اللي يحتاجه البرنامج.

## التثبيت

1. احفظ شغلك وسكّر البرامج اللي ناوي تحظرها.
2. نزّل ملف FocusLock-x64.msi من صفحة [Releases](https://github.com/MOHAMMED-HAMAD-MOHAMMED-ALHAJRI/FocusLock/releases).
3. شغّل الملف. إذا ظهرت رسالة Windows protected your PC اضغط More info ثم Run anyway. الرسالة تظهر لأن الملف غير موقّع بشهادة مدفوعة، والكود كامل موجود هنا لمن يبغى يراجعه.
4. وافق على شروط الترخيص، ثم وافق على طلب صلاحية المسؤول.
5. بعد التثبيت تلقى FocusLock في قائمة ابدأ.

البرنامج يرتبط بحساب ويندوز اللي ثبّته، فثبّته من حسابك أنت.

## الإعداد أول مرة

### إنشاء الرمز السري

افتح البرنامج وروح للإعدادات، ثم قسم رمز التطبيق والاستعادة. اكتب رمزًا من 6 إلى 12 رقمًا أو كلمة مرور من 10 إلى 128 حرفًا، واضغط إنشاء الرمز ومفتاح الاستعادة.

بيظهر لك مفتاح الاستعادة للطوارئ. انسخه واحفظه في مكان آمن قبل ما تسكّر النافذة لأنه ما يظهر مرة ثانية، وتحتاجه إذا نسيت الرمز أو بغيت توقف جلسة صارمة.

### تثبيت إضافة المتصفح

1. افتح صفحة الإضافات: chrome://extensions في Chrome أو edge://extensions في Edge.
2. فعّل وضع المطوّر (Developer mode).
3. اضغط تحميل غير مضغوط (Load unpacked) واختر المجلد المناسب:
   - Chrome: `C:\Program Files\FocusLock Ultimate\browser-extension\chrome`
   - Edge: `C:\Program Files\FocusLock Ultimate\browser-extension\edge`
4. من تفاصيل الإضافة فعّل السماح في وضع التصفح الخاص.
5. افتح صفحة التشخيص في البرنامج وتأكد إن المتصفح مكتوب جنبه "متصل".

إذا اشتغل المتصفح أكثر من 90 ثانية أثناء جلسة فيها مواقع محظورة والإضافة غير متصلة، البرنامج يقفل المتصفح. وبعد كل تحديث للبرنامج اضغط إعادة تحميل على الإضافة.

## أول جلسة مذاكرة

1. افتح قائمة الحظر واختر التطبيقات اللي تشتتك، واكتب المواقع كل موقع في سطر، ثم اضغط حفظ القائمة وأكّد بالرمز.
2. ارجع للصفحة الرئيسية واختر المدة، ثم اضغط ابدأ جلسة التركيز وأكّد بالرمز.
3. تقدر تصغّر البرنامج بعدها، وبيبقى في منطقة الإشعارات جنب الساعة.

خيارات إضافية:

- صفحة بدء جلسة تركيز: مدة بالدقائق، واستخدام قالب محفوظ، وحفظ قالب جديد.
- الجدولة: تاريخ ووقت تبدأ فيه الجلسة بنفسها مرة وحدة.
- قائمة السماح: روابط المحاضرات كاملة تبدأ بـ https://، أو تطبيقات دراسية ما تبغاها تنقفل.
- الإنهاء الإجباري: من قائمة الحظر، ينهي التطبيقات اللي ما تستجيب أو تشتغل في الخلفية بعد 5 ثوانٍ بدل 15، وممكن يضيع الشغل اللي ما انحفظ.

## إيقاف الجلسة ونسيان الرمز

| الحالة | الحل |
|---|---|
| جلسة عادية | من الصفحة الرئيسية اضغط إنهاء الجلسة مبكرًا وأدخل الرمز. |
| جلسة صارمة | من الإعدادات اكتب مفتاح الاستعادة ورمزًا جديدًا، واضغط استعادة الوصول وإنهاء الجلسة. يعطيك مفتاح استعادة جديد فاحفظه. |
| نسيت الرمز | نفس طريقة الجلسة الصارمة. |
| ضاع مفتاح الاستعادة | مسؤول الجهاز يوقف الخدمة من Services، ويحذف البرنامج من التطبيقات المثبتة، ثم يثبّته من جديد. |

التفاصيل في [SECURITY.md](SECURITY.md).

## الإزالة

1. افتح إعدادات ويندوز، ثم التطبيقات، ثم التطبيقات المثبتة، واختر FocusLock واضغط إلغاء التثبيت.
2. احذف الإضافة من صفحة إضافات المتصفح.

الإزالة تمسح بيانات الجلسة والرمز المحفوظ، وترجّع ملف hosts مثل ما كان.

## أسئلة شائعة

هل يشتغل على ويندوز 10 أو ماك أو الجوال؟
لا، يشتغل على ويندوز 11 نسخة 64-bit فقط.

إذا سكّرت البرنامج أو أعدت تشغيل الجهاز، تنتهي الجلسة؟
لا. الخدمة تشتغل في الخلفية، والمؤقت يكمل من حيث وقف.

هل أحتاج إنترنت أو حساب؟
لا، كل شي يشتغل على جهازك.

هل يحظر المواقع في Firefox والمتصفحات الثانية؟
النطاقات المحظورة تنكتب في ملف hosts فتنحظر في أغلب المتصفحات، لكن الإضافة واستثناءات المحاضرات موجودة لـ Chrome وEdge فقط. للحظر الكامل أضف المتصفح الثاني نفسه لقائمة الحظر.

ليش ويندوز يحذّر من الملف وقت التثبيت؟
لأن المثبّت غير موقّع بشهادة رقمية مدفوعة. الكود مفتوح وتقدر تبني المثبّت بنفسك.

هل أقدر أخلي شخص ثاني يحط الرمز؟
نعم. إذا حطه شخص ثاني واحتفظ بمفتاح الاستعادة، ما تقدر توقف الجلسة إلا عن طريقه.

## حدود الحماية

البرنامج يساعدك تلتزم، لكنه مو حماية مستحيل تنكسر. أي شخص عنده صلاحية مسؤول على الجهاز يقدر يوقف الخدمة ويحذف البرنامج. للحماية الأقوى خل حسابك اليومي حساب عادي (Standard)، وخل كلمة سر حساب المسؤول عند شخص ثاني.

<details>
<summary>التفاصيل التقنية</summary>

- يراقب المحرك عمليات المالك دوريًا ويعيد محاولة الإغلاق عند إعادة التشغيل. يوجد فاصل بين بدء العملية وإنهائها. التطبيق المحظور الذي يُفتح أثناء الجلسة يُغلق فورًا. التطبيق المفتوح قبل بدء الجلسة يُطلب منه الإغلاق أولًا ليحفظ عمله، ثم يُنهى مع عملياته الفرعية بعد 15 ثانية (أو 5 ثوانٍ مع الإغلاق الإجباري)، فلا يبقى في شريط النظام.
- فهرس التطبيقات يجمع العمليات ومسارات App Paths وأيقونات إلغاء التثبيت ومجلد تطبيقات قائمة ابدأ. يمكن اختيار EXE مباشرة عند غياب لعبة أو تطبيق محمول أو حزمة متجر. يمكن اختيار المطابقة باسم الملف أو بالمسار فقط أو بالتوقيع أو الناشر مع الاسم. تُطابق القاعدة التلقائية المسار، أو اسم الملف مع توقيع موثوق أو ناشر مطابق بعد التحديث. تتقدم استثناءات التطبيقات على قواعد الحظر.
- تحظر الإضافة النطاق وتوابعه. تدعم قائمة السماح رابط المحاضرة المحدد والطلبات التابعة لإطاره. يعتمد الوصول الفعلي إلى الدروس على الروابط وعمليات إعادة التوجيه ومصادر الدرس.
- تكتب الخدمة النطاقات المحظورة في ملف hosts طوال الجلسة (مع www. وm. وmobile.)، فتُحظر في كل المتصفحات وفي التصفح الخاص حتى دون الإضافة، وتُزال عند انتهاء الجلسة أو إزالة البرنامج. النطاق الذي يحتوي رابط محاضرة مسموحًا يبقى خارج hosts ويحظره المتصفح المجهّز بالإضافة فقط. إذا كانت المحاضرة تضمّن فيديو من نطاق محظور، أضف رابط التضمين نفسه كاستثناء.
- تبقى قواعد الإضافة قائمة إذا انقطع اتصالها بالخدمة حتى موعد نهاية الجلسة، وتبقى بعد إعادة تشغيل المتصفح. أثناء جلسة فيها مواقع محظورة، يُغلق Chrome أو Edge إذا عمل أكثر من 90 ثانية دون اتصال الإضافة (معطّلة أو محذوفة). بعد التحديث أعد تحميل الإضافة من صفحة الإضافات.
- حظر WFP مخصص لعناوين IPv4 وIPv6 المضافة صراحة، ومقيد بهوية المالك. يُطبق عند تفويض اتصال صادر جديد. تجنب إدخال عنوان CDN مشترك لأن العنوان قد يخدم محاضرات ومواقع متعددة. يبقى حظر مواقع الويب حسب اسم النطاق داخل المتصفحات المجهزة بالإضافة.
- تدعم الخدمة تغير الشبكة بإعادة تطبيق مرشحاتها. تُقرأ ملفات تعريف الجدار الناري عبر Windows Firewall API. المرشحات ديناميكية ويزيلها Windows بانتهاء اتصال الخدمة بمحرك WFP. تُعاد محاولة الحماية بعد استعادة الخدمة.
- قد تنقل شبكة VPN أو الوكيل الاتصالات داخل نفق. يمكن إضافة تطبيق العميل إلى قائمة الحظر. تغيير DNS أو استخدام DoH/DoT لا يغيّر مطابقة الرابط داخل الإضافة. قد يحصل متصفح آخر على عناوين مختلفة، أو يستخدم نفقًا أو اتصالًا قائمًا. يملك مسؤول Windows صلاحية إيقاف الخدمة وإزالة الحماية.
- يحتسب المؤقت الزمن المنقضي بساعة رتيبة ويحفظ نقطة استعادة كل خمس ثوانٍ. عند استعادة الخدمة يخصم مدة التوقف ويقيد المدة المتبقية بآخر قيمة محفوظة. يؤدي ارتداد الساعة قبل نقطة الحفظ عند الاستعادة إلى تحرير الجلسة. لا توجد ساعة خارجية موثوقة أثناء انقطاع الكهرباء.

قبل الاعتماد على الوضع الصارم راجع [اختبارات Windows](tests/WindowsE2E/README.md) و[إجراءات الاستعادة](SECURITY.md).

</details>

## الخصوصية

- ما فيه حساب ولا تسجيل دخول.
- البرنامج ما يجمع سجل التصفح وما يرسل بيانات لأي خادم.
- الإعدادات مشفّرة ومحفوظة في جهازك فقط، والرمز محفوظ بتشفير Argon2id.

## البناء من المصدر

البناء يحتاج ويندوز x64 و.NET 10 SDK. أول بناء يحتاج اتصال بـ NuGet، وبناء ملف MSI يحتاج WiX Toolset 3.14.1.

```powershell
dotnet build FocusLock.slnx -c Release
dotnet test FocusLock.slnx -c Release
node --test tests/Unit/extension.test.mjs tests/Unit/worker.test.mjs
./scripts/package.ps1 -WixTools "C:/path/to/wix314"
```

ملفات البرنامج تطلع في مجلد artifacts/payload، والمثبّت في artifacts/FocusLock-x64.msi. اختبار الوقت الحقيقي في tests/Integration يشغّل جلسة مدتها دقيقتين. الملف scripts/draw-logo.py يرسم الشعار وأيقونات ICO. خط العناوين Noto Kufi Arabic برخصة SIL OFL 1.1، والرخصة موجودة في installer/licenses.

### هيكل المشروع

| المجلد | المحتوى |
|---|---|
| src/FocusLock.Desktop | الواجهة ووكيل الإغلاق في جلسة المستخدم |
| src/FocusLock.Service | الخدمة: المؤقت وتطبيق الحظر والاتصال بالواجهة والإضافة |
| src/FocusLock.AppBlocking | اكتشاف التطبيقات ومطابقتها وإغلاقها |
| src/FocusLock.NetworkBlocking | ملف hosts ومرشحات WFP |
| src/FocusLock.Security | تشفير الرمز ومفتاح الاستعادة |
| src/FocusLock.Storage | حفظ الحالة في SQLite مشفّر |
| src/FocusLock.Core | النماذج المشتركة والاتصال بين الأجزاء |
| browser-extension | إضافتا Chrome وEdge |
| installer | ملفات المثبّت والرخص |
| tests | اختبارات الوحدة والتكامل وويندوز |

المساهمات مرحب بها، اقرأ [CONTRIBUTING.md](CONTRIBUTING.md). البلاغات الأمنية في [SECURITY.md](SECURITY.md)، والمكوّنات الخارجية ورخصها في [THIRD-PARTY.md](THIRD-PARTY.md).

## الرخصة

GPL-3.0-or-later، والنص الكامل في [LICENSE](LICENSE).

</div>

## English

FocusLock is a free, open-source study blocker for Windows 11. You pick the apps and websites that distract you and choose a duration, and FocusLock keeps them closed until the timer ends. Your PIN stops a normal session. A strict session can only be stopped with your recovery key.

It runs on Windows 11 x64 only (build 22000 or later), and the installer refuses older systems. It does not run on Windows 10, macOS, Linux, ARM, or phones, because enforcement depends on parts that only Windows has: a Windows service, the Windows Filtering Platform, the hosts file, and Authenticode signature checks.

<table>
<tr>
<td width="50%"><img src="docs/screens/en-light-dashboard.png" alt="Dashboard, light theme"><br><sub>Dashboard, light theme</sub></td>
<td width="50%"><img src="docs/screens/en-dark-dashboard.png" alt="Dashboard, dark theme"><br><sub>Dashboard, dark theme</sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screens/en-light-session.png" alt="Start a focus session"><br><sub>Start a focus session</sub></td>
<td width="50%"><img src="docs/screens/en-light-settings.png" alt="Settings"><br><sub>Settings</sub></td>
</tr>
</table>

### How it works

The desktop app is the control panel. A background service running as SYSTEM closes blocked apps, writes blocked domains to the hosts file, and applies WFP filters to listed IP addresses. The Chrome and Edge extensions block domains, including in private windows, and allow exact lecture links. Closing the window or restarting the PC does not end a session.

### Install

1. Download FocusLock-x64.msi from [Releases](https://github.com/MOHAMMED-HAMAD-MOHAMMED-ALHAJRI/FocusLock/releases). If SmartScreen shows a warning, click More info, then Run anyway. The installer is not code-signed.
2. Open FocusLock, go to Settings, then App PIN and recovery. Create a PIN and save the recovery key it shows you.
3. Open chrome://extensions or edge://extensions, turn on Developer mode, click Load unpacked, and select `C:\Program Files\FocusLock Ultimate\browser-extension\chrome` (or `edge`). Allow the extension in private windows.
4. Add apps and websites in Block list, then choose a duration on the Dashboard and click Start focus session.

### Stopping a session

End a normal session with your PIN. For a strict session or a forgotten PIN, enter the recovery key in Settings. An administrator can always stop the service and uninstall the app, so FocusLock is a commitment tool and not tamper-proof parental control.

### Privacy

No account, no telemetry, and no browsing history collection. Settings are encrypted and stay on your PC.

### Building

You need Windows x64 and the .NET 10 SDK, plus WiX 3.14.1 for the MSI. The commands are in the Arabic section above.

License: GPL-3.0-or-later.
