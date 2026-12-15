# Going Medieval – Arabic (عربي)

[العربية](#العربية) · [English](#english)

---

## لقطات · Screenshots

![القائمة الرئيسية · Main menu](docs/01-menu.jpg)
![شاشة التحميل · Loading screen](docs/02-loading.jpg)
![المستوطنة · Settlement](docs/03-settlement.jpg)
![لوحات المستوطن · Settler panels](docs/04-panels.jpg)
![البناء · Building](docs/05-building.jpg)
![الموسوعة · Encyclopedia](docs/06-encyclopedia.jpg)
![حدث غارة · Raid event](docs/07-raid.jpg)

---

## العربية

ترجمة عربية كاملة للعبة **Going Medieval** (حوالي 9700 سطر)، مع أداة تركيب تجعل الحروف العربية تظهر متصلة ومن اليمين إلى اليسار.

### لماذا أحتاج إلى أداة تركيب؟

اللعبة لا تدعم العربية: خطها لا يحتوي الحروف العربية، ومحرك النصوص فيها لا يوصل الحروف ولا يرتّب الأسطر بشكل صحيح. ملف الترجمة وحده يعرض مربعات أو حروفاً مقطعة. تعدّل الأداة نسختك من اللعبة على جهازك فقط، فتضيف:

- خطاً عربياً احتياطياً (Tahoma من ويندوز، ولا يُنشر معنا).
- وصل الحروف وترتيب الاتجاهات (عربي وإنجليزي وأرقام في سطر واحد).
- كسر الأسطر الطويلة بالترتيب الصحيح، ومحاذاة النص إلى اليمين.

الأداة لا تحتوي على كود اللعبة. تعدّل ملفاتك أنت وتحفظ نسخة أصلية منها بامتداد `.orig`.

### التركيب

1. أغلق اللعبة.
2. نزّل أحدث ملف `GoingMedieval-Arabic-x.y.zip` من صفحة [Releases](../../releases) وفك ضغطه كاملاً.
3. شغّل `Install.exe` (انقر مرتين). يبحث عن اللعبة في ستيم تلقائياً. إن لم يجدها فشغّله من سطر الأوامر مع مسار اللعبة: `Install.exe "D:\Games\Going Medieval"`.
4. شغّل اللعبة، وافتح الإعدادات ثم اللغة واختر **Arabic**.

يضيف المثبّت مجلد الترجمة `Arabic Localization Mod` إلى `المستندات\Foxy Voxel\Going Medieval\Mods`. إن كنت تستخدم نسخة الترجمة من الورشة فلا تُبقِ النسختين معاً.

### بعد تحديث اللعبة

يستبدل التحديث ملفات اللعبة بملفات أصلية. شغّل `Install.exe` من جديد. إن تغيّر كود اللعبة كثيراً فقد يتوقف المثبّت برسالة خطأ، فانتظر إصداراً جديداً.

### الإزالة

شغّل `Uninstall.bat`، أو في ستيم: خصائص اللعبة ← الملفات المثبتة ← التحقق من سلامة الملفات.

### المشاكل المعروفة

- في بعض صفحات الموسوعة قد يختفي النص عند تحريك شريط التمرير.
- قد يظهر بعض النص خلف أيقونات الواجهة في أشرطة معينة.
- النص المائل (القصص) يستخدم خطاً عربياً غير مائل في الأصل.
- الحروف في الأزرار الذهبية أقل وضوحاً قليلاً من الخط الأصلي.

أبلغ عن أي مشكلة في صفحة [Issues](../../issues) مع لقطة شاشة.

### البناء من المصدر

يلزم .NET SDK 8 أو أحدث ولعبة مثبّتة (لملفات المراجع). شغّل `build.ps1`.

---

## English

A complete Arabic translation of **Going Medieval** (about 9,700 strings) plus an installer that makes Arabic render correctly: connected letters, right-to-left order, right alignment and correct line wrapping.

### Why is an installer needed?

The game has no Arabic support. Its font has no Arabic glyphs and its text engine neither joins letters nor orders wrapped lines correctly, so the translation file alone shows squares or disconnected letters. The installer patches **your own copy** of the game and adds:

- an Arabic fallback font (Windows' Tahoma, not redistributed),
- Arabic letter shaping and bidirectional ordering (Arabic, English and numbers in one line),
- correct line wrapping and right alignment.

No game code is distributed. The tool modifies your files in place and keeps clean backups next to them (`*.orig`).

### Install

1. Close the game.
2. Download the latest `GoingMedieval-Arabic-x.y.zip` from [Releases](../../releases) and extract **all** of it.
3. Run `Install.exe`. It finds the game through Steam. If it cannot, run it from a terminal with the game path: `Install.exe "D:\Games\Going Medieval"`.
4. Start the game, open Settings > Language and choose **Arabic**.

The installer also copies the `Arabic Localization Mod` folder to `Documents\Foxy Voxel\Going Medieval\Mods`. If you subscribe to the same translation on the Workshop, keep only one copy.

### After a game update

An update replaces the game files with clean ones. Run `Install.exe` again. If the game code changed a lot, the installer stops with an error; wait for a new release.

### Uninstall

Run `Uninstall.bat`, or in Steam: game properties > Installed files > Verify integrity of game files.

### Known issues

- On some encyclopedia pages text can vanish while moving the scroll bar.
- Some text may be drawn behind UI icons in certain bars.
- Italic story text uses a non-italic Arabic font.
- Letters on the gold menu buttons are slightly less crisp than the original font.

Report problems in [Issues](../../issues) with a screenshot.

### Build from source

Needs the .NET SDK 8 or newer and the game installed (for reference assemblies). Run `build.ps1`.

### How it works

Hooks added with Mono.Cecil:

| Hook | Purpose |
|---|---|
| `FontFallbackSwitcher.OnLanguageChange` | installs the Arabic fallback font |
| `TMP_Text.text` / `SetText` | shapes, reorders and wraps Arabic before TextMeshPro sees it |
| `LocalizationManager.ApplyRTLfix`, `I2Utils.ReverseText` | disabled (they reversed text twice) |
| `LocalizeTarget_TextMeshPro_Label.InitAlignment_TMPro` | mirrors alignment |

All logic lives in [`src/ArabicFont/ArabicFont.cs`](src/ArabicFont/ArabicFont.cs).

---

Unofficial fan project. Not affiliated with or endorsed by Foxy Voxel or Mode 7. *Going Medieval* is their property.
Licensed under the MIT license (see `LICENSE`); Mono.Cecil is MIT licensed (see `THIRD-PARTY-NOTICES.md`).
