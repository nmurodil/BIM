# ArchHelper — arxitektura uchun g'oyalar

Quyida Revit arxitektura ishlarida vaqtni tejaydigan g'oyalar. Har biri qisqa izoh bilan.
Belgi: **[Oson]** — 1-2 kun, **[O'rta]** — 1 hafta, **[Qiyin]** — 2 hafta yoki ko'proq.

## 1. Xonalar bilan ishlash (Rooms)
- **[Oson] Room Data eksporti** — xona raqami, nomi, qavati, maydoni CSV/Excel ga. *(hozir qismi tayyor: `Rooms CSV`)*
- **[Oson] Avtomatik room tag** — barcha xonalar markaziga teg qo'yish va tekislash.
- **[O'rta] Xona tekshiruvi** — raqami yo'q, dublikat raqamli, nomi bo'sh xonalarni topish va ro'yxat qilish.
- **[O'rta] Bo'limlar jadvali** — har bir qavat va bo'lim bo'yicha maydon yig'indisi (TEP / area schedule).

## 2. Devor, pol, shift (Walls / Floors / Ceilings)
- **[Oson] Wall Type hisoboti** — har bir devor tipi bo'yicha uzunlik, maydon, hajm.
- **[O'rta] Material takeoff** — materiallar bo'yicha umumiy miqdor (m2, m3) CSV ga.
- **[O'rta] Devor tipini ommaviy almashtirish** — tanlangan devorlarda tip va qatlamlarni bir amalda o'zgartirish.
- **[Qiyin] Devor qatlamlarini tekshirish** — qatlam qalinligi yig'indisi umumiy qalinlikka mos kelmasligini topish.

## 3. Eshik va deraza (Doors / Windows)
- **[Oson] Ochilish yo'nalishini tekshirish** — tashqi devorda teskari qo'yilgan eshiklarni belgilash.
- **[O'rta] Eshik/deraza jadvali** — tip, o'lcham, soni, xona bo'yicha ro'yxat.
- **[O'rta] Raqamlash** — tanlangan eshiklarni tartib bilan avtomatik raqamlash (D-01, D-02 ...).

## 4. Chizmalar va Sheet (Views / Sheets)
- **[Oson] Batch PDF** — tanlangan sheetlarni bitta PDF faylga chiqarish. *(bajarildi: `Sheets PDF` tugmasi)*
- **[O'rta] Har qavatga plan yaratish** — Levels dan plan view va sheet avtomatik yaratish.
- **[O'rta] Sheet nomlarini tartibga solish** — nomlash qoidasini (A-101 — Plan) bir amalda qo'llash.

## 5. Model tozaligi (Quality check)
- **[Oson] Bo'sh model tekshiruvi** — warnings soni va ro'yxatini chiqarish.
- **[O'rta] Model Health** — juft (dublikat) elementlar, bir-biriga juda yaqin devorlar, uzunligi 0 bo'lgan devorlar.
- **[Qiyin] To'liq loyiha nazorati** — o'z qoidalaringiz bo'yicha checklist va hisobot (HTML/PDF).

## 5.1 Kutubxona (Families)
- **[Oson] Oila kutubxonasi** — papkadagi `.rfa` oilalarni rasm bilan ko'rsatib, loyihaga yuklash. *(bajarildi: `Kutubxona` tugmasi)*
- **[O'rta] Materiallar kutubxonasi** — `.adsklib` materiallarini ko'rsatib, loyihaga qo'shish.
- **[O'rta] Sevimlilar** — tez-tez ishlatiladigan oilalarni yulduzcha bilan belgilash.

## 6. AI va avtomatlashtirish (kelajak uchun)
- **[Qiyin] AI yordamchi** — "3-qavatdagi barcha xonalar maydonini yig'" kabi savolga javob beruvchi panel.
- **[O'rta] Family parameter manager** — oilalar parametrlarini jadval ko'rinishida ommaviy tahrirlash.

## Tavsiya (birinchi navbatda shu 3 tasi)
1. **Room tekshiruvi + avtomatik tag** — har kuni kerak bo'ladi, foydasi darhol ko'rinadi.
2. **Wall Type va Material hisoboti** — smeta va texnik hujjat uchun kerak.
3. **Batch PDF** — loyihani topshirishda vaqtni ko'p tejaydi.
