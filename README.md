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
| `Eshik va deraza` | Eshik va derazalarni **o'lchami bo'yicha markalaydi**: bir xil o'lchamdagi elementlar bir xil marka oladi (`D1`, `D2` ... / `Ok1`, `Ok2` ...). Faol planda teglar qo'yiladi va jadval ko'rsatiladi |
| `Ichki pardozlash` | Xonalar bo'yicha **ichki pardozlash jadvalini** tuzadi va `Ichki pardozlash` sheetiga qo'yadi; bino o'zgarsa jadval o'zi yangilanadi |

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

## Ichki pardozlash jadvali

`Ichki pardozlash` tugmasi loyihadagi barcha xonalarni o'qiydi, oynani ochadi va
jadvalni yangi **`Ichki pardozlash`** sheetiga chiqaradi. Sheet bo'lmasa, plugin o'zi
yaratadi. Jadval `Ichki pardozlash jadvali` chizmasida (drafting view) turadi va
sheetga shu chizma qo'yiladi. Oyna ikki varaqdan turadi: `Xonalar` va `Xulosa`.

Har xona uchun ustunlar: `№ пом.`, `Наименование`, `Этаж`, `Потолок`, `Стены`, `Пол`,
`S потолка, м²`, `S стен, м²`, `S пола, м²`, `H, м`.

- **Pol va shift maydoni** — xona maydoni (`Area`).
- **Devor maydoni** — xona perimetri x xona balandligi, undan eshik va deraza
teshiklari ayiriladi. Perimetr pardoz yuzasi (`Finish`) bo'yicha olinadi.
- **Balandlik** — xonaning yuqori chegarasi darajasi minus pol darajasi; topilmasa
element chegarasi (bounding box) ishlatiladi.
- **Pardoz kodlari** xona parametrlaridan o'qiladi: `Отделка потолка`, `Отделка стен`,
`Отделка пола` (inglizcha `Ceiling Finish`, `Wall Finish`, `Floor Finish` ham sinaladi).
Parametr bo'sh bo'lsa `—` turadi.

Pardoz kodini jadvaldagi katakda qo'lda yozish mumkin. Yuqoridagi
`Barcha xonalar uchun` maydonlari bilan kodni hamma xonaga birdan qo'llash mumkin.

### Sheetga chiqadigan jadval

Sheetdagi jadval sarlavhasi `Ichki pardozlash ishlari`. Guruhlar va ustunlar:

| Guruh | Ustunlar |
|---|---|
| — | `№`, `Nomi/ishi` |
| `Shift m²` | `Maydon m²`, `Ustunlar orasidagi suvoq/bo'yalgan`, `Gipsokarton`, `Kraxmalovka`, `Boshqa` |
| `Devor yoki parda devor m²` | `Suvoq`, `Bo'yalgan`, `Gipsokarton`, `Keramik plitka`, `Devor/ustun gipsokarton h=1500mm`, `Boshqa` |
| `Pol m²` | `Keramik plitka`, `Relin`, `Keramogranit`, `Kachuyuk`, `Baton`, `Boshqa` |
| `Plintus m` | `Plintus keramik plitka h=100mm`, `Plintus PVX h=100mm`, `Plintus keramogranit h=100mm` |
| `Otkos m` | `Deraza/eshik ochilish atrofi` |

Pastda `Jami` satri turadi. Bo'sh katak 0 emas, bo'sh qoladi: maydon faqat shu
pardoz turi bo'lsa yoziladi.

Ustun qaysi pardoz kodiga tushishi kod matnidan aniqlanadi (rus, o'zbek, ingliz):
`керам`/`keramik`/`плитк` -> keramik plitka, `керамогранит` -> keramogranit,
`гипсокартон`/`гкл` -> gipsokarton, `штукатур`/`шпакл` -> suvoq, `окрас`/`краск` ->
bo'yalgan, `релин`/`линолеум` -> relin, `бетон` -> baton, `каучук` -> kachuyuk,
`крахмал` -> kraxmalovka. Kod tanilmasa maydon `Boshqa` ustuniga tushadi.

- **Plintus uzunligi** — perimetr minus eshik kengliklari. Pol pardoziga qarab
  keramik, PVX yoki keramogranit ustuniga yoziladi.
- **Otkos uzunligi** — har teshik uchun `2 x balandlik + kenglik`.

### Jadval o'zi yangilanadi

Bino o'zgarsa (xona, devor, eshik, deraza) plugin jadvalni qayta chizadi:
o'zgarishlar tugagach 2 soniya kutadi, keyin yangilaydi. Shu plugin o'zining
tranzaksiyalari jadvalni qayta chizmaydi, shuning uchun halqa hosil bo'lmaydi.
Jadval mazmuni o'zgarmagan bo'lsa, qayta chizilmaydi.

Jadval chizmasini o'chirmang: u bo'lmasa yangilanish ishlamaydi. Sheetni
o'chirsangiz, tugma bosilganda yangi sheet yaratiladi.

Tugmalar:

- `CSV ga saqlash` — xonalar jadvali va xulosa bitta CSV faylga yoziladi.
- `Modelga yozish` — kiritilgan kodlar xona parametrlariga qaytariladi.
- `Yopish` — hech narsa yozilmaydi.

`Xulosa` varaqida har pardoz turi bo'yicha maydon yig'iladi:
`Отделка`, `Элемент` (Потолок, Стены, Пол), `Помещений`, `Площадь, м²`.
Pastda pol, devor va shift umumiy maydoni ko'rinadi.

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
3. `Kutubxona`, `Sheets PDF` yoki `Eshik va deraza` tugmasini bosing.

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
