# Changelog · سجل التعديلات

[العربية](#عربي) · [English](#english)

<!-- The "## vX.Y.Z" section is the release notes and the Telegram post (.github/scripts/telegram-release.sh): Arabic bullets, then "**English**" and the same bullets in English. Keep it short. -->

## v3.2.0
- الكمبيوتر ما ينام وهو يكتب على الجوال
- يتأكد إن حزمة التحديث لنفس الجوال
- الروت يفحص الصورة ويرفض لو فيه أكثر من جوال
- سؤال أودين صار تحذير يذكر الجوال
- سجل لكل تفليش، والنسخ ما يترك ملف ناقص
- إصلاحات: الطرفية، الإيقاف، الترجمات

**English**
- The PC stays awake while writing to a phone
- An OTA is checked against the phone
- Root checks the image; refuses with two phones
- Odin's last question is a warning naming the phone
- A log for every flash; no half-written copies
- Fixes: Terminal, Stop, translations

## v3.1.0
- شكل جديد بالنعناعي والفحمي، وأيقونة جديدة: فلاشة USB زجاجية
- «اسحب للتأكيد» للأوامر الخطيرة مثل مسح persist
- حركة أنعم للأزرار والصفحات والنوافذ
- صفحة «حول» جديدة، وبحث في السجلات، ووضع مضغوط
- إصلاحات: النسخ الاحتياطي، Payload، أودين، التحديثات

**English**
- A new mint and charcoal look, and a new glass USB stick icon
- Slide to Confirm for dangerous actions such as erasing persist
- Smoother motion for buttons, pages and dialogs
- A new About page, find in the logs, a compact density
- Fixes: backup, Payload, Odin, updates

## v3.0.0
- شكل جديد وأيقونة زجاجية جديدة: فحمي بالليلي، أبيض بالنهاري
- القائمة بمجموعات، وشريط فوق يبيّن الجوال ووضعه، وشريط حالة تحت
- قبل الفلاش ملخص واحد فيه الجوال وكل النقاط، والنتيجة على الصفحة بدل نافذة
- سجل لكل فلاش ينحفظ كملف، وزر إيقاف للأمر المعلّق
- أودين: الحد من نوع الذاكرة، والترتيب BL ثم AP ثم CP ثم CSC
- اختصارات كيبورد، والصيني والياباني والكوري كاملين

**English**
- A new look and a new glass icon: charcoal in dark, white in light
- Pages in groups, a bar above with the phone and its mode, a status bar below
- One summary before a flash with the phone and every point; the result on the page
- A log file per flash, and a Stop for a hung command
- Odin: limits from the storage type; BL, AP, CP, CSC order
- Keyboard shortcuts; Chinese, Japanese and Korean complete

## v2.9.0
- جديد: فلاش سامسونج من التطبيق في وضع التحميل: صورة وحدة، tar من Magisk، أو الروم كامل
- قبل ما يكتب: يفحص MD5 والـ lz4، وجدول PIT والموديل، ويرفض EFS وروم موديل ثاني
- لو وقف بالنص، الجوال يبقى في وضع التحميل وتفلّش مرة ثانية
- تعريف قوقل USB: يتحمّل من قوقل ويتفحص ويتثبّت، من «الإعدادات» أو فحص USB

**English**
- New: Samsung flashing in Download mode: one image, a Magisk tar, or the whole firmware
- Before writing: MD5 and lz4 checked, the PIT and model matched; EFS and other models refused
- If it stops half-way, the phone stays in Download mode, ready to flash again
- Google USB driver: downloaded from Google, checked and installed, from Settings or the USB check

## v2.8.0
- زر ؟ بكل صفحة: شرح وخطوات وتحذيرات بلغتك
- جولة ترحيب، و«الجديد» يطلع بعد كل تحديث
- تعريف سامسونج: يتحمّل من سامسونج ويتفحص توقيعه ويتثبّت
- ينبهك إذا boot مروّت، ويقترح تجرب الريكفري مؤقتاً أول
- سامسونج: حالة Knox، وخطوات Magisk أوضح (CSC أول مرة، HOME_CSC للتحديث)
- جديد: قراءة الجوال في وضع التحميل (أودين): الموديل والمنطقة وجدول PIT
- شكل جديد هادي وأيقونة رمادية، وصفحة «إعدادات» فيها حجم الخط، و«حول» جديدة
- صفحة الجوال: البوت لودر يطلع صح حتى لو الروم تقول «مقفول»

**English**
- A ? on every page: help, steps and dangers in your language
- A welcome tour, and What's new after each update
- Samsung driver: downloaded from Samsung, signature checked, installed
- A rooted boot image is named; a recovery suggests Boot once first
- Samsung: Knox status; clearer Magisk steps (CSC first, HOME_CSC to update)
- New: read a phone in Download mode (Odin): model, region and PIT
- A calm new look and a grey icon, a Settings page with text size, and a new About
- Phone page: the bootloader shows right even when the ROM says locked

## v2.7.1
- القوايم ما تبيّض وقت فحص MD5 أو الاستخراج، تبقى داكنة لين يخلص الشغل

**English**
- Lists no longer turn white during an MD5 check or an extraction; they stay dark until the work is done

## v2.7.0
- صفحة «سامسونج» جديدة: افتح روم سامسونج أو ملف الـ zip، وتأكد من MD5 لكل ملف، وطلّع boot و init_boot و super بعد فك lz4
- تشوف إذا الروم يناسب جوالك قبل Odin: الموديل، نسخة البوت لودر (الأقدم ينرفض)، أندرويد والمنطقة
- روت سامسونج بـ Magisk وملف tar لـ Odin. وقريباً: التفليش من وضع Download

**English**
- New Samsung page: open Samsung firmware or its zip, check each file's MD5, take out boot, init_boot or super with lz4 undone
- See whether the firmware suits your phone before Odin: model, bootloader binary (an older one is refused), Android and CSC
- Root a Samsung with Magisk, and a tar for Odin. Coming soon: flashing from Download mode

## v2.6.0
- إشعار التحديث: البرنامج يقولك لما ينزل إصدار جديد ويعرض التغييرات، وأنت تختار تحمّله أو لا. التحميل يتحقق من بصمة SHA-256
- خيار «فلّش على السلوتين»: أقسام الفيرموير مثل modem و boot تنكتب على a و b
- تفليش OTA: لو fastbootd رفض قسم مثل modem (زي OnePlus)، يكمل الباقي وبعدين يكتبه من البوت لودر

**English**
- Update notice: the app tells you when a new version is out and shows what changed; you choose whether to download it. The download is checked against its SHA-256
- "Flash both slots": firmware partitions such as modem and boot are written to a and b
- OTA flashing: when fastbootd refuses a partition such as modem (as on OnePlus), the rest is flashed, then it is written from the bootloader

## v2.5.2
- إصلاح أمان: صفحة «روت» كانت ممكن تفلّش جوال ثاني موصول في وضع fastboot. الحين تعيد تشغيل جوالك برقمه وما تكتب إلا عليه
- لو ما قدر يميّز جوالك، يوقف ويقولك بدل ما يخمّن
- «فحص USB» يعيد تشغيل جوال واحد محدد بس

**English**
- Security fix: the Root page could flash another phone sitting in fastboot. It now restarts your phone by its serial and writes only to it
- If it cannot tell your phone apart, it stops instead of guessing
- USB check restarts only one named phone

## v2.5.1
- إصلاح: عناصر القائمة كانت تختفي تحت الماوس والأزرار تطلع مخططة على بعض كروت الشاشة وتطبيقات التحكم عن بعد
- البرنامج صار يرسم برمجياً افتراضياً، وتقدر ترجع لكرت الشاشة من صفحة «حول»

**English**
- Fixed: menu items vanished under the mouse and buttons turned striped with some graphics drivers and remote-desktop apps
- The app now draws in software by default; the graphics card can be chosen again on the About page

## v2.5.0
- صفحة «الجوال» جديدة: مواصفات الجوال وحمايته وهو شغّال على أندرويد
- تتعرف على إضافة Fastboot Studio Companion: حالة AVB من البوت لودر وتعارض المودات
- النسخ الاحتياطية اللي على الجوال: انقلها للكمبيوتر وتحقق منها بضغطة
- إعادة التشغيل للبوت لودر أو fastbootd أو الريكفري من نفس الصفحة

## v2.4.0
- صفحة «روت» جديدة: Magisk و KernelSU و APatch في أربع خطوات
- فحص صورة الإقلاع قبل التفليش: يمنع init_boot في boot وصورة boot في vendor_boot
- يقرأ إصدار الكيرنل والـ KMI ومستوى الحماية ويحذّر لو ما تناسب جوالك
- يكشف الروت في الصورة: Magisk و KernelSU و APatch و SuSFS
- أدوات الصور تعرض تفاصيل الكيرنل والروت لصور boot

## v2.3.0
- وضع فاتح وداكن، أو مثل ويندوز (من صفحة «حول»)
- صفحة «الطرفية»: نفّذ أوامر adb و fastboot بنفسك، مع حماية الأوامر الخطرة
- مؤشر الكف صار على الأزرار بس، مو على الصفحة كلها

## v2.2.0
- بطاقة مساحة super: كم ماخذ كل سلوت وكم الفاضي
- تحذير قبل التفليش إذا الصور ما تدخل في super، مع طرق توفير المساحة
- إنشاء الأقسام الناقصة تلقائياً عند تفليش التحديث
- زر «فحص USB»: يكشف التعريف الناقص ووضع EDL و BROM

## v2.1.0
- حماية تبديل الخانة: تحذير أو منع إذا الخانة الثانية فاضية أو ما تقلع
- الأقسام الحساسة (xbl و abl و modem و persist و preloader…) تطلب كتابة اسم القسم
- زر «إقلاع مرة واحدة» يرفض init_boot و vendor_boot
- شرح أوضح لتعطيل التحقق في vbmeta

## v2.0.0
- واجهة داكنة جديدة باللغة العربية وأيقونة جديدة
- تفليش التحديثات مع التحقق من كل صورة قبل الكتابة
- أدوات الصور: simg2img و lpunpack وجمع أجزاء كوالكوم
- بناء Super مطابق لأداة أندرويد الرسمية
- نسخ احتياطي للأقسام والملفات
- لا يحتاج تثبيت: adb و fastboot مدمجة

## تفاصيل الإصدار 2.0
<a id="عربي"></a>
<div dir="rtl">

كل ما تغيّر مقارنة ببرنامج Fastboot Enhance الأصلي (1.x) للمطوّر LibXZR.

### 🎨 الواجهة والتصميم
- **تصميم داكن جديد بالكامل:**
  - قائمة جانبية بأيقونات، وبطاقات، وألوان هادئة.
  - كل النوافذ والرسائل بنفس التصميم، بما فيها شريط العنوان ونوافذ التأكيد.
- **اللغة العربية:**
  - واجهة كاملة من اليمين لليسار.
  - خط **Noto Kufi Arabic** للعربي و **Roboto** للإنجليزي، مدمجان داخل البرنامج.
  - تبديل اللغة من صفحة «حول».
- **العمليات الخطرة** (مسح، حذف، تفليش بدون تحقق) تطلب تأكيداً واضحاً باللون الأحمر.
- **أيقونة جديدة هادئة.**
- **الاسم الجديد:** Fastboot Studio، مع صفحة «حول» فيها الحقوق والرخصة وروابط المطوّر.

### 📱 الجهاز والتفليش
- **صفحة تفليش مستقلة لملفات التحديث:**
  - استخراج كل الصور بالتوازي.
  - التحقق من SHA-256 لكل صورة **قبل** كتابة أي شيء على الجوال.
  - تقدّم كل قسم وسجل مباشر.
- **فحوصات ما قبل التفليش:** البوت لودر مفتوح أو مقفل، وضع fastbootd، تحديث معلّق، أقسام COW، الخانة الحالية.
- **إلغاء تحديث Virtual A/B المعلّق** من داخل البرنامج.
- **منع الإغلاق أثناء التفليش** إلا بتأكيد، حتى لا يبقى الجوال نصف مفلّش.
- **مهلات زمنية ذكية لأوامر fastboot:** لا يعلّق البرنامج إذا توقف الجوال، ولا يقطع كتابة صورة كبيرة على USB بطيء.
- **أدوات adb و fastboot مدمجة** (platform-tools 37.0.1)، فلا تحتاج تثبيت أي شيء.

### 📦 مستخرج Payload
- **محرك استخراج جديد بالكامل:**
  - يدعم كل أنواع ضغط تحديثات A/B الحديثة (zstd و xz و bzip2 و zero و discard).
  - يعمل بالتوازي.
- **قراءة ملف التحديث zip من مكانه** بدون فك ضغطه على القرص، ويدعم ZIP64.
- **فتح تحديثات A/B الحديثة:** البرنامج الأصلي ما كان يفتحها أصلاً، لأنها مضغوطة بـ zstd وفيها عمليات تكتب إلى أكثر من موضع (extent). الآن تُكتب كل المواضع بترتيبها كما يفعل أندرويد.
- **رسائل واضحة** للتحديثات التزايدية والعمليات غير المدعومة، لكل قسم على حدة.

### 🧱 أدوات الصور (جديد)
- **فحص أي صورة:** sparse و raw و super و ext4 و EROFS و F2FS و boot و vendor_boot و vbmeta و DTBO.
- **تحويل الصيغ:**
  - `simg2img`: من sparse إلى raw، مع الأجزاء المقسّمة وفحص CRC-32.
  - `img2simg` و `simg2simg`: من raw إلى sparse، والتقسيم إلى أجزاء.
  - النتيجة مطابقة لأدوات أندرويد بايت ببايت.
- **`lpunpack`:** فك super مباشرة من صورة sparse أو مقسّمة أو raw.
- **حزم تفليش كوالكوم:**
  - فتح الأقسام المقسّمة (`super_1.img`…) حسب ملف `rawprogram*.xml` كصورة واحدة.
  - جمعها في ملف واحد بصيغة raw أو sparse.

### 🧩 بناء Super (جديد)
- **بناء `super.img`:**
  - من صور الأقسام، بتقسيم Virtual A/B أو A/B أو خانة واحدة.
  - أو بنفس تقسيم ملف super موجود.
- **قراءة حجم super ونوع التقسيم من الجوال** مباشرة.
- **العثور التلقائي على الصور المفكوكة**، فتصير خطوات فك ← تعديل ← إعادة بناء سهلة.
- **مطابقة لأداة أندرويد الرسمية:** الناتج **مطابق بايت ببايت** لأداة liblp/lpmake، وكل بناء يُقرأ من جديد ويُتحقق من كل قسم فيه.

### 💾 النسخ الاحتياطي (جديد)
- **نسخ الأقسام:**
  - عبر adb، بالروت (Magisk أو KernelSU) أو من ريكفري مخصص.
  - «تحديد المهم» يختار الأقسام الحساسة مثل IMEI و persist و modem.
  - بصمة **SHA-256** لكل صورة، وملف معلومات للجوال، وزر لفحص النسخة لاحقاً.
- **نسخ أي ملف أو مجلد** من الجوال إلى الكمبيوتر بدون روت.
- **دعم الجوال في وضع الفاست بوت:**
  - شرح ليش ما ينفع النسخ من هذا الوضع.
  - أزرار لإعادة التشغيل إلى أندرويد أو الريكفري.
  - تشغيل صورة TWRP أو OrangeFox مؤقتاً بدون تفليشها.

### 🐞 أخطاء البرنامج الأصلي التي أُصلحت
- **نجاح وهمي للتفليش:** كان التفليش يُعتبر ناجحاً مهما كانت نتيجة fastboot، والآن تُفحص النتيجة.
- **تعليق البرنامج:** كان أمر fastboot المعلّق يعلّق البرنامج، أو يبقى ممسكاً بالجوال بعد الإغلاق.
- **مسار fastboot.exe:** كان يُبحث عنه في مجلد التشغيل بدل مجلد البرنامج، فيفشل عند التشغيل من اختصار.
- **أسماء أقسام خطرة:** أسماء الأقسام من ملف التحديث كانت تُستخدم كأسماء ملفات مباشرة، فاسم مثل `../../x` يكتب خارج المجلد المختار.
- **فرق التوقيت:** التواريخ كانت تُحوّل بفرق توقيت ثابت (UTC+8).
- **التحديثات بدون تواقيع:** عرض معلومات تحديث بدون تواقيع كان يسبب خطأ.

### ⚙️ تحت الغطاء
- **نقل البرنامج إلى ‎.NET 8**، كملف تنفيذي واحد لا يحتاج تثبيت.
- **فصل المحرك عن الواجهة** في مكتبة مستقلة (FastbootEnhance.Core)، مع أداة سطر أوامر:
  `info` و `extract` و `verify` و `imginfo` و `simg2img` و `img2simg` و `lpunpack` و `combine` و `mksuper`.
- **137 اختباراً آلياً**، منها مقارنات بايت ببايت مع أدوات أندرويد الرسمية.
- **اختبار تلقائي على ويندوز** يشغّل البرنامج بجوال وهمي:
  - يمر على كل الصفحات بالعربي والإنجليزي.
  - يتحقق من نتيجة كل عملية بالبصمة.
  - يحفظ صور الشاشات.

</div>

---

<a id="english"></a>
## Version 2.3 in short
- **Light and dark** appearance, or **as Windows**, chosen on the About page.
- **Terminal** page: type adb and fastboot commands and run them with the bundled tools.
  - Quick commands, history (Up/Down), a working folder (`cd`, or drop a file on the line to add its path), Stop.
  - Commands that could brick the phone ask for a typed word first: critical partitions, `flashing lock`, `dd` to a partition. Commands that wipe data ask too.
- The hand cursor shows only on what can be clicked, not across whole pages.

## Version 2.2 in short
- **Super space** card on the Device page (fastbootd): what slot a, slot b and update copies
  (COW) take in super, and about how much is free.
- **Room check before flashing** in fastbootd: when the images are known not to fit in super,
  the app says by how much and what could make room (the other slot's partitions, COW
  partitions or a pending update) before anything is written.
- **Missing partitions are created**: when an OTA writes logical partitions the phone does not
  have, they are created in super (empty) and then flashed. The note explains fastbootd's
  `default` group. The manual Create window carries the same note.
- **USB check** on the device list: reads what Windows sees on USB and tells a missing or broken
  driver (with the steps to fix it), Qualcomm EDL (9008), MediaTek BROM/preloader, Unisoc and
  Samsung download modes, and a phone in Android (offering to reboot it to the bootloader).

## Version 2.1 in short
- **Slot switch protection**: reads `slot-successful`, `slot-unbootable` and `slot-retry-count`.
  A slot that has not booted yet warns; an unbootable slot or one with no retries left asks in
  red; in fastbootd, a target slot whose logical partitions are missing or empty is refused.
  A bootloader that reports nothing does not block.
- **Critical partitions** (xbl, abl, tz, aop, hyp, devcfg, keymaster, modem, modemst, fsg,
  persist, frp, devinfo, preloader, lk, nvram, nvdata, seccfg…): flash and erase need the
  partition name typed.
- **Boot once** on the Device page: reads the image header and refuses init_boot (no kernel)
  and vendor_boot; in fastbootd it offers the bootloader first.
- **vbmeta**: the question explains that verification off needs an unlocked bootloader and
  usually a data wipe.
- Releases are also published when a `v*` tag is pushed.

## Version 2.0 in detail

Everything that changed compared with the original Fastboot Enhance 1.x by LibXZR.

### 🎨 Interface
- A new dark design throughout: navigation rail with icons, cards, calm colours. Every window and
  message box, title bar included, uses the same theme.
- **Arabic** with a complete right-to-left layout; **Noto Kufi Arabic** and **Roboto** embedded;
  language switch on the About page.
- Destructive actions (erase, delete, unverified flash) ask clearly, in red.
- New, calmer icon. New name, Fastboot Studio, with an About page for credits, license and links.

### 📱 Device and flashing
- A dedicated **Flash** page for OTAs: every image extracted in parallel and checked against its
  SHA-256 **before** anything is written; per-partition progress and a live log.
- **Pre-flash checks**: bootloader lock state, fastbootd, pending update, leftover COW partitions,
  current slot.
- **Cancel a pending Virtual A/B update** from the app.
- Closing the app mid-flash needs confirmation.
- Sensible fastboot time limits: a hung phone no longer freezes the app, and slow USB never cuts a
  large image off halfway.
- adb and fastboot (platform-tools 37.0.1) bundled.

### 📦 Payload Dumper
- New extraction engine: every compression a current A/B OTA uses (zstd, xz, bzip2, zero,
  discard), decoded in parallel.
- OTA zips read in place, never unpacked to disk; ZIP64 handled.
- Current A/B OTAs open: the original refused them (zstd, and operations writing to several extents,
  "Multiple dst in one operation"). Extents are now written in manifest order, as AOSP does.
- Clear, per-partition messages for incremental packages and unsupported operations.

### 🧱 Image Tools (new)
- Inspect sparse, raw, super, ext4, EROFS, F2FS, boot, vendor_boot, vbmeta and DTBO images.
- `simg2img` (split parts, CRC-32 checks), `img2simg` and `simg2simg`, byte-identical to AOSP.
- `lpunpack` straight from sparse, split or raw super.
- Qualcomm flash packages: partitions in pieces (`super_1.img` … via `rawprogram*.xml`) open as one
  image and can be combined into one raw or sparse file.

### 🧩 Build Super (new)
- Build `super.img` from partition images: Virtual A/B, A/B, single slot, or the layout of an
  existing super.
- Read the size of super and the slot layout from the phone.
- Unpacked images are found by themselves: unpack → modify → rebuild.
- Output byte-identical to AOSP liblp/lpmake; every build is read back and checked partition by
  partition.

### 💾 Backup (new)
- Partition backups over adb with root (Magisk / KernelSU) or a custom recovery; critical
  partitions (IMEI, persist, modem…) preselected; SHA-256 for every image, a device info file, and
  a check for later.
- Copy any file or folder from the phone, no root needed.
- A phone in fastboot is recognised: the page explains why, reboots it to Android or recovery, or
  boots a TWRP / OrangeFox image once without flashing it.

### 🐞 Bugs of the original that were fixed
- A flash reported success whatever fastboot returned; the exit code is checked now.
- A hung fastboot call froze the app, or kept holding the USB device after closing.
- fastboot.exe was looked up in the working directory, so starting from a shortcut could fail.
- Partition names from the manifest were used as file names as they were; `../../x` wrote outside the
  chosen folder.
- Timestamps were converted with a fixed UTC+8 offset.
- Showing a package without signatures threw.

### ⚙️ Under the hood
- Ported to .NET 8; one self-contained executable.
- Engine split into a UI-free library (FastbootEnhance.Core) with a command line tool:
  `info`, `extract`, `verify`, `imginfo`, `simg2img`, `img2simg`, `lpunpack`, `combine`, `mksuper`.
- 137 automated tests, including byte-for-byte comparisons with AOSP's own tools.
- A Windows CI run drives the real app against fake devices through every page, in English and
  Arabic, checks each result by hash and saves the screenshots.

## v1.4.0
- First FastbootStudio release, based on FastbootEnhance by xzr467706992.
- Fastboot toolbox and Payload.bin dumper for Windows: fastboot vars, reboot to
  fastbootd, bootloader, recovery or system, switch A/B slots, flash and erase
  partitions, manage logical partitions, flash Payload.bin in fastbootd and extract
  single images from it.
- English, Chinese, Japanese and Korean.
