# Mini Order App

Basit urun listeleme, urun arama, siparis olusturma ve siparis detay goruntuleme uygulamasi.

## Teknolojiler

- Backend: ASP.NET Core Web API, .NET 8
- ORM: Entity Framework Core
- Database: SQLite
- Cache: IMemoryCache
- Frontend: React + Vite
- Test: xUnit, EF Core SQLite in-memory

## 1. Uygulama nasil calistirilir?

Gereksinimler:

- .NET 8 SDK
- Node.js 20.19 veya uzeri

Backend:

```bash
cd backend/MiniOrderApp.Api
dotnet restore
dotnet run
```

API varsayilan olarak `http://localhost:5000` adresinde calisir. Swagger arayuzu:

```text
http://localhost:5000/swagger
```

Frontend:

```bash
cd frontend
npm install
npm run dev
```

React uygulamasi varsayilan olarak `http://localhost:5173` adresinde calisir.

Testler:

```bash
cd backend/MiniOrderApp.Tests
dotnet test
```

Not: Backend calisirken tekrar build veya test alirsaniz Windows dosya kilidi nedeniyle hata gorebilirsiniz. Bu durumda calisan API terminalini durdurup komutu tekrar calistirin.

Veritabani uygulama ilk acildiginda migration ile olusturulur ve en az 5 ornek urun seed edilir.

## API endpointleri

- `GET /api/products`
- `GET /api/products?search=keyboard`
- `GET /api/products/{id}`
- `POST /api/orders`
- `GET /api/orders`
- `GET /api/orders/{id}`

Ornek siparis istegi:

```json
{
  "customerName": "Example Customer",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 2, "quantity": 4 }
  ]
}
```

## 2. Problemi hangi parcalara ayirdiniz?

Problemi dort parcaya ayirdim:

- Urunlerin listelenmesi, detayinin getirilmesi ve aranmasi
- Siparis olusturma kurallari
- Siparis listesi ve siparis detayi
- React ekranlari ve API hata/loading durumlari

Backend tarafinda controller'lar HTTP giris cikisindan, service siniflari business kurallarindan, DbContext ise veri modelinden sorumludur.

## 3. Database modelini neden bu sekilde olusturdunuz?

Uc ana tablo kullandim:

- `Products`: stok kodu, isim, fiyat ve mevcut stok bilgisini tutar.
- `Orders`: musteri adi, olusturma tarihi ve toplam tutari tutar.
- `OrderItems`: siparisteki urunleri, miktari, siparis anindaki birim fiyati, urun adini ve stok kodunu tutar.

Siparis kaleminde `UnitPrice`, `ProductName` ve `ProductStockCode` snapshot olarak saklanir. Boylece urun fiyati veya adi daha sonra degisse bile gecmis siparisin tutari ve detayi degismez.

## 4. Kod organizasyonunu neden bu sekilde tercih ettiniz?

Case kapsaminda ileri seviye mimari gerekmedigi icin basit katmanli bir yapi tercih ettim. Controller'lar ince tutuldu, siparis kurallari `OrderService` icinde toplandi. Gereksiz abstraction eklemeden okunabilir ve test edilebilir bir yapi hedeflendi.

## 5. Siparis ve stok islemlerinde veri butunlugunu nasil sagladiniz?

Siparis olusturma sirasinda once urunlerin varligi ve stok yeterliligi kontrol edilir. Daha sonra siparis kaydi ve stok dususleri ayni EF Core transaction'i icinde kaydedilir. Herhangi bir urunde stok yetersizse siparis olusturulmaz ve hicbir stok azaltilmaz.

## 6. Cache'i nerede ve neden kullandiniz?

`ProductService` icinde urun listesi, arama sonuclari ve urun detayi `IMemoryCache` ile cache'lenir. Urun verileri siparis ekranlarinda sik okundugu icin kisa sureli cache API yanitlarini hizlandirir.

## 7. Stok degistiginde cache'i nasil yonettiniz?

Siparis basariyla olusturulduktan sonra urun stoklari degistigi icin urun cache key'leri temizlenir. Boylece sonraki urun listesi veya urun detayi istegi guncel stok bilgisini database'den okur.

## 8. Sure nedeniyle tamamlamadiginiz veya sadelestirdiginiz noktalar nelerdir?

Docker, authentication, urun yonetimi ve gelismis UI tasarimi eklenmedi; task kapsaminda zorunlu olmadiklari icin sade tutuldu. Stok eszamanlilik senaryolari icin daha ileri optimistic concurrency kontrolu eklenebilir.

## 9. Hangi AI araclarini kullandiniz?

Kod olusturma, task maddelerini parcalara ayirma ve kontrol listesi icin ChatGPT/Codex kullanildi.

## 10. AI tarafindan uretilen kodlari nasil kontrol ettiniz?

Kodlar requirement maddelerine gore gozden gecirildi. Ozellikle siparis olusturma, stok dusme, fiyat snapshot'i, transaction kullanimi, hata cevaplari, cache temizligi ve test senaryolari kontrol edildi.

## 11. Calismaya yaklasik ne kadar zaman ayirdiniz?

Yaklasik 4-6 saatlik odakli bir calisma olarak planlandi.

## Test edilen business senaryolari

- Yetersiz stok durumunda siparis olusturulmaz ve stok azalmaz.
- Yeterli stok oldugunda siparis olusturulur, toplam tutar hesaplanir ve stoklar dogru azalir.
