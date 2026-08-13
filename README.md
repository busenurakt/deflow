# deposystem

deposystem; ürün, stok, müşteri, sipariş, fatura, rapor ve yönetim işlemlerini tek panelde toplayan ASP.NET Core + React tabanlı mini ticari yönetim uygulamasıdır.

## Özellikler

- Rol bazlı giriş: Admin, Sales, Warehouse
- Token kontrollü API erişimi ve role göre yetki sınırları
- Admin kullanıcı yönetimi: kullanıcı ekleme, rol güncelleme, şifre yenileme ve güvenli silme
- Ürün listeleme, arama, kategori ve stok filtresi
- Admin ürün ekleme, güncelleme ve güvenli silme
- Stok güncelleme ve zorunlu işlem gerekçesi
- Müşteri ekleme, güncelleme, silme ve siparişte gerçek müşteri seçimi
- Sipariş oluşturma, durum güncelleme, iptal ve admin silme
- Sipariş detay modalı ve KDV/firma bilgili PDF fatura indirme
- Günlük satış, çok satan ürünler, tamamlanma oranı ve özet dashboard metrikleri
- Sipariş arama, durum ve tarih filtresi
- Firma ayarları, audit log ve JSON yedek indirme
- SQLite migration + seed data
- xUnit business testleri

> Not: İlk kurulumda demo kullanıcı, ürün, müşteri ve sipariş verileri seed edilir. Bu veriler task/demo sunumu için akışları hızlı göstermeyi sağlar; production kullanımda sadece development ortamına alınabilir veya ilk kurulum ekranıyla değiştirilebilir.

## Teknolojiler

- Backend: ASP.NET Core Web API, .NET 8
- ORM: Entity Framework Core
- Database: SQLite
- Cache: IMemoryCache
- Frontend: React + Vite
- Test: xUnit, EF Core SQLite in-memory

## Kurulum

Gereksinimler:

- .NET 8 SDK
- Node.js 20.19 veya üzeri

Backend:

```bash
cd backend/MiniOrderApp.Api
dotnet restore
dotnet run --urls http://localhost:5000
```

Frontend:

```bash
cd frontend
npm install
npm run dev
```

Uygulama:

```text
http://localhost:5173
```

Swagger:

```text
http://localhost:5000/swagger
```

## Demo Kullanıcılar

```text
admin / Admin123!   -> tüm yönetim yetkileri
satis / Satis123!   -> müşteri ve sipariş işlemleri
depo  / Depo123!    -> stok ve sipariş durumu işlemleri
```

## Test

```bash
cd backend/MiniOrderApp.Tests
dotnet test
```

## Temel API Endpointleri

- `POST /api/auth/login`
- `POST /api/auth/register`
- `GET /api/auth/me`
- `GET /api/products`
- `POST /api/products`
- `PUT /api/products/{id}`
- `PATCH /api/products/{id}/stock`
- `DELETE /api/products/{id}`
- `GET /api/customers`
- `POST /api/customers`
- `PUT /api/customers/{id}`
- `DELETE /api/customers/{id}`
- `POST /api/orders`
- `GET /api/orders`
- `GET /api/orders/{id}`
- `PATCH /api/orders/{id}/status`
- `POST /api/orders/{id}/cancel`
- `GET /api/orders/{id}/invoice`
- `GET /api/orders/analytics`
- `GET /api/admin/audit`
- `GET /api/admin/users`
- `POST /api/admin/users`
- `PUT /api/admin/users/{id}`
- `DELETE /api/admin/users/{id}`
- `GET /api/admin/backup`
- `GET /api/admin/settings`
- `PUT /api/admin/settings`

## Mimari Notlar

Controller katmanı HTTP giriş-çıkışından sorumludur. Business kuralları service sınıflarında tutulur. `OrderService` sipariş ve stok bütünlüğünü transaction ile korur. `ProductService` sık okunan ürün listelerini kısa süreli cache'ler ve stok/ürün değişimlerinde cache'i temizler.

Sipariş kalemlerinde ürün adı, stok kodu ve birim fiyat snapshot olarak saklanır. Böylece ürün bilgisi sonradan değişse bile geçmiş siparişin tutarı ve faturası bozulmaz.

Silme işlemleri bilinçli şekilde sınırlandırılmıştır: geçmiş siparişi olan ürün veya müşteri silinmez, sipariş silme ise admin rolüne ayrılmıştır. Yönetim işlemleri audit log'a yazılır.
