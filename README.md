# deposystem

deposystem; ürün, stok, müşteri, sipariş, fatura, rapor ve yönetim işlemlerini tek panelde toplayan ASP.NET Core + React tabanlı mini ticari yönetim uygulamasıdır.

## Özellikler

- Firma bazlı çoklu kullanım: her kayıt olan kullanıcı kendi şirket hesabını açar
- Firma içinde tekil kullanıcı adı ve opsiyonel firma koduyla giriş
- Rol bazlı giriş: Admin, Sales, Warehouse
- Token kontrollü API erişimi ve role göre yetki sınırları
- PBKDF2 ile güçlendirilmiş şifre saklama
- Admin kullanıcı yönetimi: kullanıcı ekleme, rol güncelleme, şifre yenileme ve güvenli silme
- Ürün listeleme, arama, kategori ve stok filtresi
- Admin ürün ekleme, güncelleme ve güvenli silme
- Stok güncelleme ve zorunlu işlem gerekçesi
- Müşteri ekleme, güncelleme, silme ve siparişte gerçek müşteri seçimi
- Sipariş oluşturma, durum güncelleme, iptal ve admin silme
- Sipariş detay modalı ve KDV/firma bilgili PDF fatura indirme
- Sipariş CSV raporu indirme ve veritabanı seviyesinde tarih/durum filtresi
- PWA manifest, ikon ve offline ekran desteği
- Günlük satış, çok satan ürünler, tamamlanma oranı ve özet dashboard metrikleri
- Firma ayarları, audit log ve JSON yedek indirme
- PostgreSQL migration + development demo seed data
- xUnit business testleri

> Not: Demo ürün ve müşteri verileri sadece `Development` ortamında `SeedDemoData=true` iken eklenir. Production için `SeedDemoData=false` ayarı hazırdır.
> Production ortamında `ConnectionStrings__DefaultConnection` ve `Auth__TokenSigningKey` değerleri ortam değişkeni olarak verilmelidir.

## Teknolojiler

- Backend: ASP.NET Core Web API, .NET 8
- ORM: Entity Framework Core
- Database: PostgreSQL
- Cache: IMemoryCache
- Frontend: React + Vite
- Test: xUnit, EF Core SQLite in-memory
- Dev DB: Docker Compose + PostgreSQL 16

## Kurulum

Gereksinimler:

- .NET 8 SDK
- Node.js 20.19 veya üzeri
- Docker Desktop

PostgreSQL başlatma:

```bash
docker compose up -d postgres
```

Backend:

```bash
cd backend/MiniOrderApp.Api
dotnet tool restore
dotnet ef database update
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

## Demo Kullanım

Yeni firma hesabı açmak için giriş ekranındaki `Üye ol` sekmesinden firma adı, ad soyad, kullanıcı adı ve şifre girilir. İlk kullanıcı otomatik olarak `Admin` rolüyle oluşturulur.

Girişte firma kodu opsiyoneldir. Aynı kullanıcı adı birden fazla firmada varsa firma kodu girilerek doğru firma hesabına giriş yapılır. Firma kodu oturum bilgisinde firma adının yanında görünür.

## Test

```bash
dotnet test backend/MiniOrderApp.Tests/MiniOrderApp.Tests.csproj
npm --prefix frontend run build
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
- `GET /api/orders/export.csv`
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

Her ana tabloda `CompanyId` bulunur. API servisleri her sorguda oturumdaki şirket kimliğine göre filtreleme yapar, böylece farklı firmaların ürün, müşteri, sipariş, ayar ve audit verileri birbirine karışmaz.

Sipariş kalemlerinde ürün adı, stok kodu ve birim fiyat snapshot olarak saklanır. Böylece ürün bilgisi sonradan değişse bile geçmiş siparişin tutarı ve faturası bozulmaz.

Silme işlemleri bilinçli şekilde sınırlandırılmıştır: geçmiş siparişi olan ürün veya müşteri silinmez, sipariş silme ise admin rolüne ayrılmıştır. Yönetim işlemleri audit log'a yazılır.
