# ArchHelper

Autodesk Revit uchun arxitektura yordamchi plugini.

- Revit: **2027**
- .NET: **10.0 (net10.0-windows)**
- Til: **C#**

## Hozir nima bor

| Tugma | Vazifasi |
|---|---|
| `Kutubxona` | Papkadagi oilalarni (mebel, santexnika, eshik...) katta rasmi bilan ko'rsatadi, tanlanganini loyihaga yuklaydi |
| `Sheets PDF` | Barcha sheetlarni **bitta PDF** faylga chiqaradi, tartib sheet raqami bo'yicha |
| `Qavatlarni sozlash` | Qavatlarni katak bilan belgilab bir vaqtda faollashtiradi, qavatlar orasidagi masofani sozlaydi va yangi qavat qo.shadi |
| `Listlar` | Ro'yxatdan list amalini tanlaydi: `Tartiblash` yoki `List qo'shish` |
| `Tartiblash` | Listlar raqamini tartib bilan qayta yozadi: "00" (betlik) listdan keyingi listlar tanlangan raqamdan boshlanadi |
| `List qo'shish` | Oxirgi listdan nusxa olib yangi list yasaydi: faqat nomi va raqami boshqa bo'ladi |
| `Pardozlash` | Har xona uchun pardozni tanlaydi: chapda xonalar va filtr, o'ngda xona turi shabloni, devor (pastki/yuqori zona), pol va shift. Qatlamlar qalinligi, sarfi va GOST/SP me'yori bilan ko'rinadi |
| `AI Render` | KS_Plugin AI Render kabi oyna: faol ko'rinishni AI orqali render qiladi (Interior / Exterior / Floor Plan) va natijani yangi Drafting View ga qo'yadi |
| `Jadvallar` | Ro'yxatdan jadval turini tanlaydi: `Ichki pardozlash jadvali`, `Pol jadvali`, `Eshik va derazalar jadvali` yoki `Listlar jadvali`. Tanlangan jadval Revit jadvali (schedule) bo'lib yasaladi |

Har tugmada nomiga mos rasm bor: `Kutubxona` — tokchadagi kitoblar,
`Sheets PDF` — varaq va qizil "PDF" yozuvi. Rasmlar kodda chiziladi
(`RibbonIcons.cs`), alohida rasm fayli kerak emas.

Tugmalar Revit lentasidagi **BIM** tabida turadi. Tab plugin o'rnatilgach Revit
ishga tushganda o'zi paydo bo'ladi.

Tugma bosilganda kichik oyna ochiladi va saqlash joyini tanlashni so'raydi:

1. **Loyiha yonidagi PDF papkasi** — `.rvt` fayl turgan papkada `PDF` papkasi
   yaratiladi va PDF shu yerga yoziladi. Loyiha hali saqlanmagan bo'lsa, bu
   tanlov o'chirilgan turadi.
2. **Boshqa joyni tanlash** — tanlansa papka oynasi ochiladi, joyni o'zingiz
   ko'rsatasiz.

Keyin `PDF chiqarish` tugmasini bosing. Fayl nomi: `<loyiha nomi>_<sana_vaqt>.pdf`.
Tartib: `A-1`, `A-2`, `A-10` — ya'ni sonlar son sifatida solishtiriladi.

### Sheets PDF qanday sozlanadi (`SheetsToPdfCommand.cs`)

- `Combine = true` — hamma sheet bitta faylga tushadi.
- `PaperFormat = Default` — har sheet o'z varaq o'lchamida chiqadi.
- `HideCropBoundaries`, `HideScopeBoxes`, `HideReferencePlane`, `HideUnreferencedViewTags` — sheetda ko'rinmas chiziqlar PDF ga tushmaydi.
- `ColorDepth = Color` — rangli chiqarish. Oq-qora kerak bo'lsa `GrayScale` qiling.

## Qavatlarni sozlash

`Loyiha` panelidagi `Qavatlarni sozlash` tugmasi oynani ochadi:

- yuqorida loyihadagi barcha qavatlar: nomi, balandligi (metr), holati;
- har bir qavat yonida katakcha (galochka);
- pastda `Pastdagi qavat` ro'yxati va `Masofa, m` maydoni (standart 3.00 m);
- `Yangi qavat nomi` maydoni (standart `Qavat N`).

`Qo'shish` tugmasi yangi qavatni tanlangan qavatdan `Masofa` qadar yuqoriga
qo'yadi. Yana bosilsa, keyingi qavat oxirgi qavatdan shu masofada qo'shiladi:
shu bilan qavatlar orasidagi masofa bir xil bo'ladi. Qo'shilgan qatorlar
`yangi` deb belgilanadi va qalin shriftda turadi; kerak bo'lmasa `O'chirish`
bilan olib tashlanadi. Bir xil nomli qavat ikki marta qo'shilmaydi.

### Qavatlarni faollashtirish

Kerakli qavatlarning yonidagi katakchani belgilang va `Faollashtirish` ni
bosing. Belgilangan hamma qavat bir vaqtda tayyorlanadi:

- qavat hali loyihaga yozilmagan bo'lsa, plugin uni o'zi yozadi;
- qavatning reja ko'rinishi bo'lmasa, uni yasaydi;
- ko'rinish Project Browser'da mavjud qavat rejalari turgan guruhga tushadi
  (masalan, `Plany etazhey (PE_Model)`);
- birinchi belgilangan qavatning rejasi ochiladi va aktiv bo'ladi.

Avval `Saqlash` bosish shart emas. Katakcha belgilanmasa, `Faollashtirish`
faqat tanlangan qatorga ishlaydi (qatorga ikki marta bosish ham shunday).
Ro'yxatda aktiv qavat `faol` deb belgilanadi.

Ko'rinish nomi qavat nomi bo'ladi. Eski versiyada nom oxiriga son qo'shilgan
bo'lsa (masalan `Qavat 5 2`), nom bo'sh bo'lganda plugin uni qavat nomiga
qaytaradi.

### Saqlash

`Saqlash` yangi qavatlarni loyihaga yozadi, lekin reja ko'rinishini yasamaydi.
Oyna yopilmaydi. `Yopish` bosilganda oyna yopiladi, yozilgan qavatlar loyihada
qoladi.

### Ko'rinishni olib tashlash

Kerakli qavatlarni belgilab `Olib tashlash` tugmasini bosing: shu qavatlarning
reja ko'rinishlari Project Browser'dan o'chadi. Tasdiq oynasi chiqadi, chunki
ko'rinishdagi chizmalar ham o'chadi. Qavatning o'zi loyihada qoladi. Keyin
`Faollashtirish` bosilsa, ko'rinish yana yasaladi.

## Pardozlash

Oynadagi `Sastav qo'lda` tugmasi yangi sastav yaratadi: sirt (devor, pol, shift),
nom va qatlamlar (`Qatlam nomi`, `Qalinlik, mm`). Qatlamlar soni cheklanmagan.
Saqlangan sastavlar ro'yxatga qo'shiladi va shu kompyuterda saqlanadi
(`%APPDATA%\Autodesk\BIM\custom-finishes.json`). Pol jadvalida rasm qatlamlar
soniga qarab o'zi moslashadi.

`Arxitektura` > `Pardozlash` barcha xonalarni **chapda ustun** qilib ko'rsatadi.
Ro'yxat ustidagi maydon xonani nomi yoki raqami bo'yicha filtrlaydi.
Xonani tanlasangiz, o'ng tomonda pardoz menyusi ochiladi:

- `Xona turi (shablon)` — tayyor to'plam: `Sanuzel (1.5 m plitka)`, `Oshxona (0.6 m fartuk)`,
  `Yashash xonasi`, `Yotoqxona`, `Koridor`, `Ofis`, `Texnik xona`. Shablon tanlansa
  darhol qo'llanadi. Xona nomi bo'yicha mos shablon o'zi tanlanadi
  (masalan `Sanuzel 1` uchun sanuzel shabloni).
- `Pastki zona materiali` — devor pastki qismi (masalan `Keramik plitka`).
- `Pastki zona balandligi, m` — pastki zona qancha baland (masalan sanuzelda `1.5`).
  `Butun devor` tugmasi balandlikni xona balandligiga teng qiladi.
- `Yuqori zona materiali` — zonadan tepadagi qism (masalan `Yuviladigan boyoq`).
- `Pol` va `Shift` — ro'yxatdan tanlanadi.

Pastda tanlangan materialning **qatlamlari GOST tartibida** ko'rinadi: asos (suvoq)
dan boshlanib, ustki qatlam (plitka, bo'yoq) bilan tugaydi. Har qatlamda qalinligi,
1 m² ga sarfi va me'yor hujjati yoziladi. Masalan keramik plitka:

```
1. Suvoq - tsement-qum, tekislash - 15 mm, 26 kg/m2 (GOST 31357-2007)
2. Grunt - beton-kontakt - 0.2 mm, 0.4 kg/m2 (SP 71.13330.2017)
3. Gidroizolyatsiya - 2 qatlam mastika - 1.5 mm, 2 kg/m2 (GOST R 72260-2025)
4. Plitka kleyi - 5 mm, 5 kg/m2 (GOST 31357-2007)
5. Keramik plitka - 8 mm, 1.03 m2/m2 (GOST 13996-2019)
6. Zatirka - fuga - 0.5 mm, 0.4 kg/m2 (GOST 31357-2007)
   Jami qalinlik 30.2 mm - 34 kg/m2 + 1.03 m2/m2 - xona uchun 300 kg + 9 m2
```

Pastda zona yuzalari ham ko'rinadi: pastki zona (0 - 1.5 m) va yuqori zona
(1.5 - 3 m) har biri o'z m² bilan. Har zona uchun material miqdori shu yuzadan
hisoblanadi.

Tekshiruv: xona ho'l bo'lsa (nomida `sanuzel`, `vann`, `hojatxona`, `dush`) va
tanlangan devor yoki pol materiali ho'l xonaga mos bo'lmasa, pastda
`DIQQAT:` yozuvi chiqadi. Zona balandligi xona balandligidan katta bo'lsa ham
ogohlantirish chiqadi.

Tugmalar:

- `Saqlash` — xona sozlamasi yozuvga tushadi, ro'yxatda `*` belgisi chiqadi.
- `Barchaga` — tanlangan xona sozlamasi ro'yxatdagi hamma xonaga ko'chadi.
- `Spetsifikatsiya (CSV)` — xonalar va qatlam qalinliklari CSV faylga yoziladi.
  Excelda nuqta-vergul bilan ajraladi, o'zbek harflari to'g'ri chiqadi.
- `Jadvalni yangilash` — o'zgargan xonalar xona parametrlariga yoziladi va
`Ichki pardozlash jadvali` qayta yasaladi. Shuning uchun material jadvalda
avtomatik ko'rinadi.
- `Yopish` — hech narsa yozilmaydi.

Zona ishlashi: pastki material `BIM Devor` parametriga, yuqori material
`BIM Devor yuqori` parametriga, zona balandligi `BIM Devor zona` parametriga
yoziladi. Pol `BIM Pol`, shift `BIM Shift` parametriga tushadi. Barcha xona
parametrlari plugin o'zi qo'shadi (umumiy parametr fayli), qo'lda yaratish shart emas.

### Qaysi me'yor hujjatlar ishlatiladi

Qatlam tarkibi, qalinligi va sarf quyidagi hujjatlarga bog'langan:

| Hujjat | Nimani beradi |
|---|---|
| `SP 71.13330.2017` | Ichki pardozlash ishlari: suvoq, shpaklyovka, bo'yoq, plitka, oboy |
| `SP 29.13330.2011` | Pol: styajka (20 mm dan kam emas), tekislash qatlami |
| `GOST 31189-2015` | Quruq qurilish aralashmalarining turlari |
| `GOST 31357-2007` | Tsement asosidagi quruq aralashma: suvoq, kley, styajka, fuga |
| `GOST R 58279-2024` | Gips asosidagi shpaklyovka va suvoq aralashmasi |
| `GOST 13996-2019` | Keramik plitka (eski `GOST 6787-2001` o'rniga) |
| `GOST R 72260-2025` | Ho'l xona gidroizolyatsiyasi (bir qatlam 0.5 - 1.0 mm) |
| `GOST 6266-97` | Gipsokarton list |
| `GOST 6810-2002` | Oboy |
| `GOST 7251-2016` | PVX linoleum |
| `GOST 32304-2013` | Laminat |
| `GOST 862.1-2020` | Parket |
| `GOST 35355-2026` | Suv dispersiyali bo'yoq |

Qalinlik va sarf o'rtacha qiymat: aniq miqdor ishlab chiqaruvchining
texnik hujjatiga qarab farq qiladi. `SP 71.13330.2017` (7.4.15-band) kley
qatlami ishlab chiqaruvchi ko'rsatgan qiymatdan oshmasligini talab qiladi.

## Ichki pardozlash jadvali

`Jadvallar` > `Ichki pardozlash jadvali` loyihadagi barcha xonalarni o'qiydi va
jadvalni **oynada** ko'rsatadi. Oyna ikki varaqdan turadi: `Xonalar` va `Xulosa`.
Oynada `Jadvalni yaratish` bosilsa Revit jadvali (schedule) yasaladi.

Oynadagi ustunlar: `№ пом.`, `Наименование`, `Этаж`, `Потолок`, `S потолка, м²`,
`Стены`, `S стен, м²`, `Пол`, `S пола, м²`, `Плинтус, м`, `Откос, м`, `H, м`.
Eshik va deraza ustunlari olib tashlandi: jadvalda faqat pardozlash turadi.

- **Pol va shift maydoni** — xona maydoni (`Area`).
- **Devor maydoni** — xona perimetri x xona balandligi, undan eshik va deraza
teshiklari ayiriladi. Perimetr pardoz yuzasi (`Finish`) bo'yicha olinadi.
- **Balandlik** — xonaning yuqori chegarasi darajasi minus pol darajasi; topilmasa
element chegarasi (bounding box) ishlatiladi.
- **Pardoz kodlari** xona parametrlaridan o'qiladi: `Отделка потолка`, `Отделка стен`,
`Отделка пола` (inglizcha `Ceiling Finish`, `Wall Finish`, `Floor Finish` ham sinaladi).
Parametr bo'sh bo'lsa `—` turadi.
- **Plintus uzunligi** — perimetr minus eshik kengliklari.
- **Otkos uzunligi** — har teshik uchun `2 x balandlik + kenglik`.

Pardoz kodini jadvaldagi katakda qo'lda yozish mumkin. Yuqoridagi
`Barcha xonalar uchun` maydonlari bilan kodni hamma xonaga birdan qo'llash mumkin.

`Devor (pastki)`, `Shift` va `Pol` ustunlarida faqat material nomi emas, balki
qatlamlar zanjiri turadi. Tartib: asosdan oxirgi qatlamga. Masalan:
`Штукатурка цементно-песчаная, Грунтовка глубокого проникновения, Шпатлевка стартовая, Шпатлевка финишная, Краска водоэмульсионная` yoki
`Штукатурка цементно-песчаная, Грунтовка глубокого проникновения, Гидроизоляция обмазочная, Плиточный клей, Керамическая плитка, Затирка для швов`.
Qatlam nomlari rus tilida.
Shlifovka kabi material bo'lmagan ish usullari zanjirga kirmaydi. Oyna bu
zanjirdan material nomini o'zi topadi, shuning uchun tanlov buzilmaydi.

Maydonlar shunday hisoblanadi:

- **Shift yuzasi** — xonaning o'z yuzasi.
- **Pol yuzasi** — xona yuzasi + eshik osti. Eshik osti = eshik kengligi x devor
  qalinligi. Ikkita xona orasidagi eshik osti **bir marta** hisoblanadi: uni
  ro'yxatda birinchi turgan xona oladi, qo'shni xona olmaydi. Shu sababli pol
  yuzasi shift yuzasidan katta bo'ladi.

Teshiklar (eshik va deraza) devor maydoni, plintus va otkos hisobida
ishtirok etadi. Ular uchun alohida jadval: `Eshik va derazalar jadvali`.

Tugmalar:

- `CSV ga saqlash` — jadval Excel uchun CSV faylga yoziladi: xonalar qatorlarda,
har bir pardoz sastavi alohida ustunda, yuza turi (Shift, Devor, Pol) guruh
sarlavhasida, oxirida `Jami` qatori.
- `Jadvalni yaratish` — qiymatlar xona parametrlariga yoziladi va Revit jadvali
(`Ichki pardozlash jadvali`) yasaladi. Jadval Project Browser >
`Schedules/Quantities` (Jadvallar) ichida turadi; listga o'zingiz tortasiz.
- `Bekor qilish` — hech narsa yaratilmaydi, oyna yopiladi.

Jadval ustunlari: `№`, `Xona`, keyin **har bir xil pardoz sastavi uchun alohida
ustun** (sarlavhada faqat sastav turadi), oxirida `Plintus, m` va `Otkos, m`.
Bir xil turdagi ustunlar ustida bitta birlashgan guruh sarlavhasi turadi:
`Shift, m²`, `Devor, m²`, `Pol, m²` (masalan shift pardozining 2 xil sastavi
bo'lsa, `Shift, m²` sarlavhasi ostida 2 ustun turadi). Xona qatorida maydon faqat
shu xonada bo'lgan sastav ustunida turadi, boshqa ustunlarda `0` bo'ladi. Shu
sababli turli pardozlar bitta katakka qo'shilib ketmaydi. Oxirida `Jami` qatori
har bir ustun bo'yicha umumiy yuzani yig'adi.

Ustunlar xonalardagi sastavlar bo'yicha har safar yangidan tuziladi: yangi sastav
qo'shilsa yoki o'zgarsa, jadval qayta yasaladi. Devor zona bo'lsa (masalan
sanuzelda 1.5 m plitka), devor maydoni pastki va yuqori qismga balandlik
nisbatida bo'linadi va har biri o'z sastavi ustuniga yoziladi.
Jadval xona parametrlaridan o'qiydi, shuning uchun model o'zgarsa qiymatlar o'zi yangilanadi.
Har bir sastav ustuni uchun xonada `BIM Shift 01`, `BIM Devor 01`, `BIM Pol 01`
kabi parametrlar yaratiladi (nom o'zgarmaydi, qiymat sastavga mos yoziladi).

Pardoz materiali (Отделка) modelda berilmagan bo'lsa, uni oynada `Потолок`,
`Стены` va `Пол` kataklariga qo'lda yozasiz. Yozilgan matn `BIM Devor` va
`BIM Pol` parametrlariga saqlanadi va keyingi ochilishda ham ko'rinadi.

## AI Render

`Arxitektura` > `AI Render` oynasi KS_Plugin AI Render bilan bir xil ko'rinishda.
Faol ko'rinish (reja, fasod yoki 3D) AI orqali render qilinadi va natija yangi
`AI Render - <ko'rinish nomi> (<vaqt>)` drafting view ga rasm bo'lib qo'yiladi.

Oynada:

- `Prompt` — istalgan tilda uslub, material, rang va tafsilotlar tavsifi.
- `AI Engine` — `Fast` yoki `Ultra`.
- `Render Style` — `photoreal`, `cgi_render`, `freehand_sketch`, `clay_model`,
  `illustration`, `watercolor`, `cad`, `raw`.
- `Geometry Mode` — `precise` yoki `creative`.
- `Interior` — xona turi, interyer uslubi (izohi bilan), yoritish, kayfiyat,
  mebel bilan to'ldirish darajasi.
- `Exterior` — kamera burchagi, joy turi, kun vaqti, ob-havo.
- `Floor Plan` — reja rejimi, chizma uslubi, rang rejimi, 3D ko'rinish turi,
  devor uslubi.
- Pastdagi katta tugma joriy bo'limga qarab `Render INTERIOR`,
  `Render EXTERIOR / FACADE` yoki `Render FLOOR PLAN` bo'ladi.

Render bosilganda faol ko'rinish PNG qilib olinadi va rasm tavsifi bilan birga
Google Gemini kalitiga yuboriladi. Kalit build vaqtida plugin ichiga qo'shiladi
(maxfiy `src/ArchHelper/ai-key.txt` faylidan, u git ga tushmaydi). Kalitda rasm
limiti bo'lmasa (Gemini bepul rejimida rasm chiqmaydi), plugin o'zi bepul
Pollinations xizmatidan rasm so'raydi. Prompt o'zbek yoki rus tilida bo'lsa,
Gemini matn modeli uni ingliz tiliga o'giradi.

## Pol jadvali

`Jadvallar` > `Pol jadvali` har bir xil pol sastavi uchun bitta qator yasaydi.
Avval oyna ko'rinadi, unda `Jadvalni yaratish` bosilsa Revit jadvali (`Pol jadvali`)
yasaladi. Bir xil pol sastavli barcha xonalar bitta qatorga yig'iladi.

Ustunlar:

- `Xonalar` — shu sastavdagi xonalar raqamlari: `3, 4, 5, ...`
- `Satx` — shartli belgi, birinchi harflar: `R` (linoleum), `KGr` (keramogranit),
  `K` (keramik plitka), `L` (laminat), `P` (parket), `N` (nalivnoy pol).
- `Chizma` — pol qatlamlari qirqimi: pastda mavjud pol, tepada pardoz
  qatlamlari, o'ngda raqamli strelka. Raqamlar sastav bilan bir xil:
  `1` — eng yuqori qatlam, oxirgi raqam — eng pastki (mavjud pol). Oynada chizma chiziladi.
  Revit jadvalida shu ustunga rasm qo'yiladi (`BIM Pol chizma rasm` parametri):
  rasm jadvalni varaqqa (sheet) qo'yganda ko'rinadi. Revit jadval ko'rinishining
  o'zida rasm o'rniga fayl nomi turadi. Rasm parametri bog'lanmasa, ustunga
  qatlamlar raqamlari matn bo'lib yoziladi.
- `Pol sastavi` — ruscha qatlamlar ro'yxati, ustki qatlamdan boshlanadi. Har bir
  qatlam yangi qatorda turadi:
  `1. Покрытие – ... – 3 мм.` / `2. ...` / ... / `6. Существующий пол, состав.`
- `Maydon, m²` — shu sastavdagi barcha xonalarning jami pol yuzasi.

Oynada `CSV ga saqlash` ham bor. Pol qiymatlari xona parametrlariga yoziladi
(`BIM Pol xonalar`, `BIM Pol belgi`, `BIM Pol chizma`, `BIM Pol sastav`,
`BIM Pol maydon`), shuning uchun model o'zgarganda jadval qiymatlari o'zi yangilanadi.
Pol sastavi bo'lmagan xonalar jadvalga kirmaydi.

## Eshik va derazalar jadvali

`Jadvallar` > `Eshik va derazalar jadvali` avval jadvalni **oynada** ko'rsatadi.
Oynada `Jadvalni yaratish` bosilsa **bitta** Revit jadvali yasaladi:
`BIM jadvallari - Eshik va deraza jadvali`. Bu multi-kategoriya jadvali: tepada
`Eshik bloklari`, pastda `Deraza bloklari` bo'limi turadi.

Ustunlar: `№`, `Material`, `Nomlanishi`, `Soni`, `m² 1 dona`, `Eslatma, m²`.
Bir xil `№` (markirovka tiporazmer) bitta qatorga yig'iladi. Marka ichida har
tur alohida satrda turadi. Oynaning pastida jami dona va jami maydon ko'rinadi.

- `№` — modeldagi `Маркировка типоразмера` (tur markirovkasi) parametri. Uni
  o'zingiz qo'yasiz.
- `Material` — eshik/deraza **turi**ning materiali (`BIM Material` tur parametri).
  Katakni oynada qo'lda tahrirlash mumkin; yozilgan matn tiporazmerga saqlanadi
  va keyingi ishga tushirishda o'chirilmaydi.
- `Nomlanishi` — qisqa nom: `Eshik 960x2080` yoki `Deraza 1470x1760`
  (`BIM Nomi` tur parametri). O'lcham millimetrda.
- `Soni` — shu qatordagi elementlar soni (`Количество`).
- `m² 1 dona` — bir dona maydoni: kenglik x balandlik (`BIM m² 1 dona` tur parametri).
  Kenglik/balandlik parametri bo'lmasa, o'lcham oila geometriyasidan olinadi.
  U ham bo'lmasa, o'lcham `№` (markirovka) matnidan olinadi: `960x2080`.
- `Eslatma, m²` — shu qatordagi elementlarning umumiy maydoni (`BIM Jami, m²` nusxa parametri).
- `BIM Turi` — bo'lim nomi (`Eshik bloklari` yoki `Deraza bloklari`). Ustun
  yashiringan, u faqat bo'lim sarlavhasi uchun ishlatiladi.

Jadval yasalganda shu to'rt parametr qiymatlari avtomatik yoziladi. Revit API
ojali bilan hisoblanadigan ustun (formula) yarata olmaydi, shuning uchun maydon
qiymatlari parametrga yoziladi.

Model o'zgarsa, qiymatlar o'zi yangilanadi: plugin ichida `BimUpdater`
(`IUpdater`) turadi. U eshik/deraza qo'shilganda yoki o'zgarganda, xona va devor
o'zgarganda ishlaydi. Shu sababli jadvalni qayta yasash kerak emas. Xona 200 tadan
ko'p bo'lsa, xona qiymatlari faqat buyruq bilan yangilanadi.

`BIM` > `Jadvallar` > `Yangilash` tugmasi hamma qiymatni bir bosishda qayta
hisoblaydi: eshik/deraza o'lchami, maydoni, turi, xona pardozlashi. Jadval
joyida bo'lsa, u qayta yasalmaydi (sheetdan siljimaydi), faqat qiymatlar
yangilanadi. Jadval yo'q bo'lsa yoki eski turda bo'lsa, qayta yasaladi.

`Xulosa` varaqida har pardoz turi bo'yicha maydon yig'iladi:
`Отделка`, `Элемент` (Потолок, Стены, Пол), `Помещений`, `Площадь, м²`.
Pastda pol, devor va shift umumiy maydoni ko'rinadi.

## Listlarni tartiblash

`Loyiha` > `Listlar` > `Tartiblash` listlar raqamini tartib bilan qayta yozadi.

1. Oyna **birinchi list qanday raqamlansin** deb so'raydi:
   `1, 2, 3 ...` yoki `01, 02, 03 ...` yoki `Boshqa:` (raqamni o'zingiz
   yozasiz, masalan `A-01`).
2. Ro'yxatda har listning hozirgi raqami, yangi raqami va nomi darhol ko'rinadi.
3. `Tartiblash` bosilsa raqamlar loyihaga yoziladi.

Qoidalar:

- `00` raqamli list (betlik) o'zgarmaydi.
- Qolgan listlar hozirgi raqami tartibida turadi (`9` `10` dan oldin, `A-2`
  `A-10` dan oldin) va tanlangan raqamdan boshlab ketma-ket raqamlanadi.
- `01` tanlansa ikki xona saqlanadi: `01`, `02`, `03` ... `10`.
- `Boshqa` da yozilgan matndagi raqam boshlanish bo'ladi, oldidagi matn
  (masalan `A-`) hamma listga qo'shiladi va undan keyingi raqam o'sha joyda
  o'zgaradi: `A-01`, `A-02`, `A-03` ...
- Raqam takrorlanmasligi uchun plugin avval vaqtinchalik raqam qo'yadi, keyin
  yakuniy raqamni yozadi.
- List bo'lmasa yoki raqam o'zgarmasa, oyna `Tartiblash` tugmasini o'chiq tutadi
  va sababini pastda yozadi.

## List qo'shish

`Loyiha` > `Listlar` > `List qo'shish` yangi list (sheet) yasaydi.

Plugin oxirgi tartib raqamdagi listni namuna oladi. Yangi list o'sha listning
ostiga tushadi. Faqat nomi va raqami boshqa bo'ladi: shtamp, bo'lim (Sheet
Collection), `Раздел проекта` va boshqa parametrlar o'sha listdan olinadi.

Oyna 2 narsani so'raydi:

1. **List nomi** — nomni yozasiz.
2. **List raqami** — oxirgi listning raqamidan keyingi raqam o'zi yoziladi:
   oxirgi list `03` bo'lsa `04`, `A-01` bo'lsa `A-02`. Nol soni va harf qismi
   saqlanadi.

Oynada namuna list ko'rinadi: `03   Plan   (AR)`. Pastdagi ro'yxatda loyihadagi
listlar turadi. `Qo'shish` bosilsa list loyihaga yoziladi.

Qoidalar:

- `00` raqamli list (betlik) namuna bo'lmaydi: raqam qolgan listlardan olinadi.
- Raqam band bo'lsa, oyna o'sha raqamni qabul qilmaydi va qizil yozuv bilan
  aytadi.
- Raqamni qo'lda o'zgartirsangiz ham bo'ladi.
- Yangi list Project Browser da namuna listning bo'limi ichida turadi.
- Loyihada list bo'lmasa, birinchi shtamp bilan bo'sh list yasaladi.

## Listlar jadvali

`Jadvallar` > `Listlar jadvali` loyihadagi mavjud listlarni (sheet) o'zi oladi va
jadvalga list raqamini, list nomini avtomatik yozadi. Qatorlarni qo'lda yozish
shart emas.

Jadval nomi: `BIM jadvallari - Listlar`. U Project Browser > Schedules/Quantities
(Jadvallar) ichida turadi.

- Ustunlar: `Sheet Number` (list raqami) va `Sheet Name` (list nomi).
- Yangi list qo'shsangiz yoki list nomini o'zgartirsangiz, jadval o'zi to'ladi.
- Jadval allaqachon bo'lsa, ikkinchisi yasaladi emas: plugin mavjudini aytadi.
- Loyihada list bo'lmasa, plugin "list topilmadi" deb aytadi va jadval yasamaydi.

## Kutubxona

`Kutubxona` tugmasi yangi oyna ochadi. Oyna ikki qismga bo'lingan:
chapda papkalar daraxti, o'ngda tanlangan papkadagi oilalar rasmi bilan
(240x296 katak, rasm 220x220).

- **Papka:** standart papka `Hujjatlarim\SSRevit_Library`. `Papka tanlash...`
bilan boshqa papka tanlash mumkin. Tanlangan papka eslab qolinadi:
`%LOCALAPPDATA%\BIM\library.txt`.
- **Papkalar (chap tomon):** daraxt papka ichidagi tartibni takrorlaydi:
Мебель, Окна\Для России\ГОСТ ... kabi. Asosiy papkalar **qalin** yozuv va ko'k
papka belgisi bilan turadi, ichki papkalar oddiy yozuvda. Papka tanlansa,
faqat shu papka ochiladi va ichki papkalari ko'rinadi; boshqa papkalar yopiladi.
Shu papka va uning ichidagi barcha oilalar o'ngda chiqadi.
`Hammasi` — butun kutubxona.
- **Qidiruv:** tanlangan papka ichida oila nomi bo'yicha filtrlaydi.
- **Loyihaga yuklash:** oila ochiq loyihaga qo'shiladi (modelga qo'yilmaydi).
- **Modelda joylashtirish:** oila yuklanadi va Revit joylashtirish rejimiga
o'tadi. Sichqoncha bilan joylashtiring, tugatish uchun `Esc` bosing.
- Rasmni ikki marta bosish — darrov loyihaga yuklaydi.

Rasm qayerdan olinadi: Revit har `.rfa` faylni saqlaganda ichiga 128x128 PNG
preview yozadi. Plugin shu rasmni fayldan o'qiydi va 220x220 ga kattalashtiradi.
Revit ni ochish shart emas, shuning uchun ro'yxat tez chiqadi. O'qilgan rasmlar
`%LOCALAPPDATA%\BIM\Thumbs` papkasida keshlanadi.

Bir vaqtda 250 tagacha katak ko'rsatiladi. Ko'proq oila bo'lsa, chapdan papka
tanlang yoki qidiruvni ishlating.

> Eslatma: kutubxona `.rfa` oilalar bilan ishlaydi. Materiallar (`.adsklib`)
> hozircha qo'shilmagan.

## Papka tuzilishi

```
Test/
  build.ps1                     # build skripti
  IDEAS.md                      # g'oyalar ro'yxati
  src/ArchHelper/
    ArchHelper.csproj           # loyiha fayli
    ArchHelper.addin            # Revit manifest
    App.cs                      # ribbon (tab va tugmalar)
    RibbonIcons.cs              # tugma rasmlari (kodda chiziladi)
    Commands/
      SheetsToPdfCommand.cs
      FamilyLibraryCommand.cs      # Kutubxona tugmasi
    Library/
      LibraryForm.cs               # kutubxona oynasi (WinForms)
      LibraryRequestHandler.cs     # yuklash/joylashtirish (Revit oqimi)
      FamilyThumbnail.cs           # .rfa ichidagi rasmni o'qish
      LibraryItem.cs
      LibrarySettings.cs           # tanlangan papkani eslab qolish
```

## O'rnatish (exe bilan)

`dist` papkasida ikki fayl bor:

| Fayl | Vazifasi |
|---|---|
| `BIM.exe` | Pluginni Revit ga o'rnatadi |
| `BIM-uninstall.exe` | Pluginni Revit dan o'chiradi |

1. Revit ni yoping.
2. `BIM.exe` ni ikki marta bosing. "O'rnatildi" degan oyna chiqadi.
3. Revit ni oching. Yuqori lentada (ribbon) **BIM** tabi o'zi chiqadi.

O'chirish: `BIM-uninstall.exe` ni ikki marta bosing (yoki Windows
"Ilovalar" ro'yxatidan "BIM for Revit" ni o'chiring).

### Oynasiz (silent) rejim

```
BIM.exe --silent
BIM-uninstall.exe --silent
```

Natija `%TEMP%\ArchHelperSetup.log` fayliga yoziladi. Kod 0 — muvaffaqiyat.

### O'rnatuvchi nima qiladi

- `ArchHelper.dll` va `ArchHelper.addin` ni shu papkaga yozadi:
  `%APPDATA%\Autodesk\Revit\Addins\2027`
- O'chiruvchini shu papkaga nusxalaydi: `%LOCALAPPDATA%\BIM`
- Windows "Ilovalar" ro'yxatiga yozadi (registry: HKCU).

Installer `ArchHelper.dll` ni o'z ichiga oladi, shuning uchun exe yakka o'zi ishlaydi.
Revit ochiq bo'lsa, o'rnatuvchi ishlamaydi — avval Revit ni yoping.

## Build qilish

```powershell
.\build.ps1
```

Yoki to'g'ridan-to'g'ri:

```powershell
dotnet build src/ArchHelper/ArchHelper.csproj
```

Build tugagach DLL va `.addin` fayl avtomatik shu papkaga ko'chiriladi:

```
%APPDATA%\Autodesk\Revit\Addins\2027
```

## Revit da ko'rish

1. Revit 2027 ni qayta ishga tushiring.
2. Lentada (ribbon) **BIM** tabini toping.
3. `Kutubxona`, `Sheets PDF` yoki `Jadvallar` tugmasini bosing.
   `Jadvallar` ro'yxatidan jadval turini tanlang.

## O'chirish

`%APPDATA%\Autodesk\Revit\Addins\2027` papkasidan `ArchHelper.dll` va `ArchHelper.addin` fayllarini o'chiring.

## Yangi buyruq qo'shish

1. `src/ArchHelper/Commands/` papkasiga yangi `.cs` fayl yozing:

```csharp
[Transaction(TransactionMode.ReadOnly)]
public class MeningCommandim : IExternalCommand
{
    public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
    {
        // kod
        return Result.Succeeded;
    }
}
```

2. `App.cs` dagi `CreateRibbon` ichida tugma qo'shing:

```csharp
panel.AddItem(new PushButtonData(
    "MeningTugmam",
    "Mening\nTugmam",
    assemblyPath,
    "ArchHelper.Commands.MeningCommandim"));
```

3. `.\build.ps1` ni ishlating va Revit ni qayta oching.
