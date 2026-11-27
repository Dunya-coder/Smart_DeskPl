# Smart Desk Platform (1-4 Sinflar Planshet Portali)

1–4 sinf maktab o‘quvchilarining partaga o‘rnatilgan planshetlari uchun yaratilgan interaktiv ta’lim platformasi.

## Asosiy imkoniyatlar

- **1–4 sinf darsliklari:** Barcha sinflar va fanlar bo‘yicha darsliklarni planshetning o‘zida ochib, sahifalab o‘qish (uydan kitob olib kelish shart emas).
- **Gamifikatsiya:** Darslik o‘qish orqali tangalar (`Coins`) va yulduzlar (`Stars`) yig‘ish hamda sinf peshqadamlar jadvali (`Leaderboard`).
- **Tadbirlar va musobaqalar:** Ustozlar tomonidan maktab tadbirlari va bellashuvlar e’lonlarini joylash va o‘quvchilarning ro‘yxatdan o‘tishi.
- **To‘garak va premium kurslar:** Qo‘shimcha darsdan tashqari kurslar katalogi va yozilish imkoniyati.
- **Ustoz boshqaruv paneli:** Yangi darslik qo‘shish, barcha planshetlarga xabarnoma yuborish va o‘quvchilar faolligini kuzatish.

## Texnologiyalar

- **Backend:** .NET 9 Minimal Web API
- **Ma'lumotlar bazasi:** SQLite (`Microsoft.Data.Sqlite`) — birinchi ishga tushirishda avtomatik yaratiladi va boshlang‘ich ma’lumotlar bilan to‘ldiriladi
- **Frontend:** HTML5, Tailwind CSS, Lucide Icons

## Ishga tushirish

```bash
cd SmartDeskBackend
dotnet run --urls "http://localhost:5000"
```

Brauzerda `http://localhost:5000` manzilini oching.

## Demo kirish PIN-kodlari

- **O‘quvchilar:**
  - Ali Valiyev (1-sinf) — PIN: `1111`
  - Madina Karimova (2-sinf) — PIN: `2222`
  - Jasur Alimov (3-sinf) — PIN: `3333`
  - Zuhra Qosimova (4-sinf) — PIN: `4444`
- **Ustoz:**
  - Ustoz Nilufar — PIN: `7777`
