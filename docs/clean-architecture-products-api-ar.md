
# Clean Architecture في ASP.NET Core — مثال Products API

<img width="1536" height="1024" alt="Clean Architecture API Blueprint-1" src="https://github.com/user-attachments/assets/12bbe2d3-f6a4-4cb3-8e5d-149f87348035" />


> [!abstract] الفكرة في سطرين
> هنقسم مشروع المنتجات لأجزاء، كل جزء له مسؤولية واضحة. والأهم إن اعتماد الكود يبقى ناحية قلب النظام: **Domain**، والتفاصيل الخارجية زي قاعدة البيانات تفضل برّه.

<span style="color:#60a5fa"><strong>🔵 API</strong></span> واجهة HTTP · <span style="color:#4ade80"><strong>🟢 Application</strong></span> حالات الاستخدام · <span style="color:#fb923c"><strong>🟠 Domain</strong></span> قواعد وقلب النظام · <span style="color:#c084fc"><strong>🟣 Infrastructure</strong></span> قاعدة البيانات والتفاصيل التقنية

> [!info] عرض الألوان
> الألوان هنا HTML بسيطة، فغالبًا بتظهر في Obsidian. لو الـCSS أو الـHTML متعطّل عندك، الرموز الملونة وأسماء الطبقات هتفضل واضحة.

## 1. نبدأ بـ Three-Tier Architecture

في تقسيم Three-Tier المعتاد عندنا ثلاث طبقات:

| الطبقة | بتعمل إيه؟ | مثال |
|---|---|---|
| Presentation | تستقبل إدخال المستخدم وتعرض النتيجة | Controllers وViews |
| Business Logic (BLL) | تنفذ قواعد الشغل | حساب الخصم والتحقق من الطلب |
| Data Access (DAL) | تتعامل مع التخزين | SQL وEntity Framework |

```mermaid
flowchart TD
    U[المستخدم] --> P[Presentation<br/>Controllers / Views]
    P --> B[Business Logic<br/>قواعد الشغل]
    B --> D[Data Access<br/>EF Core / SQL]
    D --> DB[(قاعدة البيانات)]
    classDef p fill:#2563eb,color:#fff,stroke:#1d4ed8
    classDef b fill:#16a34a,color:#fff,stroke:#15803d
    classDef d fill:#9333ea,color:#fff,stroke:#7e22ce
    class P p
    class B b
    class D d
```

مثلًا لو غيرت شكل صفحة المنتجات، غالبًا هتعدل Presentation. ولو غيرت نسبة الخصم، هتعدل Business Logic. ولو بدلت SQL Server بـ PostgreSQL، التغيير يتركز في Data Access **بشرط** إن العقود وطريقة التعامل ما اتغيروش.

> [!warning] الاستقلال نسبي
> المعمارية بتقلل تأثير التعديلات بين الطبقات، لكنها مش بتضمن إن أي تغيير في طبقة عمره ما يأثر على غيرها. لو غيرت شكل البيانات اللي طبقة بترجعها، والطبقة اللي فوقها معتمدة على الشكل القديم، ممكن تحتاج تعدل الاتنين.

## 2. طيب Clean Architecture بتضيف إيه؟

Clean Architecture مش خاصة بالـAPI؛ تنفع مع MVC وغيره. هي فصل مسؤوليات مع قاعدة مهمة: **التفاصيل الخارجية تعتمد على قلب النظام، مش القلب هو اللي يعتمد عليها**.

لو غيرنا واجهة MVC إلى API، أو بدّلنا قاعدة البيانات أو ORM، المفروض حالات الاستخدام وقواعد الشغل تفضل مستقرة قدر الإمكان.

### رسمة الطبقات

```mermaid
flowchart LR
    subgraph Outer[التفاصيل الخارجية]
      API["🔵 API<br/>HTTP وControllers"]
      INF["🟣 Infrastructure<br/>EF Core وSQL"]
    end
    subgraph Core[قلب التطبيق]
      APP["🟢 Application<br/>Use Cases والعقود"]
      DOM["🟠 Domain<br/>Entities وقواعد العمل"]
    end
    API --> APP
    INF --> APP
    APP --> DOM
    INF --> DOM
    classDef api fill:#2563eb,color:#fff,stroke:#1d4ed8
    classDef app fill:#16a34a,color:#fff,stroke:#15803d
    classDef dom fill:#ea580c,color:#fff,stroke:#c2410c
    classDef inf fill:#9333ea,color:#fff,stroke:#7e22ce
    class API api
    class APP app
    class DOM dom
    class INF inf
```

> [!tip] الأسهم معناها إيه؟
> الأسهم في رسمة الاعتماد معناها إن المشروع اللي عند بداية السهم بيستخدم أو يعرف أنواعًا من المشروع اللي عند رأس السهم. اتجاهها مش بالضرورة هو اتجاه رحلة طلب المستخدم وقت التشغيل.

## 3. شكل Solution Explorer لمثال Products API

الأربعة دول **Projects منفصلين**، لكل واحد ملف `.csproj`، مش مجرد أربع مجلدات داخل مشروع واحد.

```text
ProductsSolution
│
├── Products.API/                         🔵 Presentation
│   ├── Controllers/
│   │   └── ProductsController.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── Products.API.csproj
│
├── Products.Application/                 🟢 Use Cases
│   ├── Products/
│   │   ├── GetProducts/
│   │   │   └── GetProductsQuery.cs
│   │   └── CreateProduct/
│   │       └── CreateProductCommand.cs
│   ├── Interfaces/
│   │   └── IProductRepository.cs
│   ├── DTOs/
│   │   └── ProductDto.cs
│   ├── DependencyInjection.cs
│   └── Products.Application.csproj
│
├── Products.Domain/                      🟠 Core
│   ├── Entities/
│   │   └── Product.cs
│   ├── Enums/
│   │   └── ProductStatus.cs
│   └── Products.Domain.csproj
│
└── Products.Infrastructure/              🟣 Technical details
    ├── Data/
    │   └── ApplicationDbContext.cs
    ├── Repositories/
    │   └── ProductRepository.cs
    ├── DependencyInjection.cs
    └── Products.Infrastructure.csproj
```

### مسؤولية كل مشروع

#### 🟠 `Products.Domain` — قلب النظام

فيه الـEntities وقواعد العمل المهمة. `Product` بيمثل المنتج جوه النظام. في نظام مستشفى مثلًا، الـEntities ممكن تكون `Patient` و`Doctor` و`Appointment`.

```csharp
namespace Products.Domain.Entities;

public class Product
{
    public int Id { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }

    public Product(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("اسم المنتج مطلوب.", nameof(name));
        if (price < 0)
            throw new ArgumentOutOfRangeException(nameof(price));

        Name = name;
        Price = price;
    }
}
```

الـDomain ما يعرفش ASP.NET Core ولا Controllers ولا EF Core ولا SQL Server. خلي القواعد المهمة هنا بدل ما تتبعثر في الـAPI.

#### 🟢 `Products.Application` — العمليات اللي التطبيق بيقدمها

فيه الـUse Cases، زي: عرض المنتجات، جلب منتج بالـID، إضافة وتعديل وحذف منتج. وينظم الطلب والنتيجة والتعامل مع العقود.

**عقد الـRepository** — بنحدد المطلوب من غير تفاصيل التخزين:

```csharp
using Products.Domain.Entities;

namespace Products.Application.Interfaces;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(
        CancellationToken cancellationToken = default);
}
```

**DTO** — شكل البيانات اللي نحتاج نعرضها أو ننقلها:

```csharp
namespace Products.Application.DTOs;

public sealed record ProductDto(int Id, string Name, decimal Price);
```

**Use Case مبسط لقراءة المنتجات:**

```csharp
using Products.Application.DTOs;
using Products.Application.Interfaces;

namespace Products.Application.Products.GetProducts;

public sealed class GetProductsQuery(IProductRepository repository)
{
    public async Task<IReadOnlyList<ProductDto>> ExecuteAsync(
        CancellationToken cancellationToken = default)
    {
        var products = await repository.GetAllAsync(cancellationToken);
        return products
            .Select(p => new ProductDto(p.Id, p.Name, p.Price))
            .ToList();
    }
}
```

الـApplication عارف العقد `IProductRepository`، لكن مش عارف البيانات جاية من SQL Server ولا ملف ولا خدمة خارجية.

#### 🟣 `Products.Infrastructure` — التنفيذ التقني

فيه EF Core و`DbContext` وتنفيذ الـRepository وإعدادات قاعدة البيانات والخدمات الخارجية.

```csharp
using Microsoft.EntityFrameworkCore;
using Products.Domain.Entities;

namespace Products.Infrastructure.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}
```

```csharp
using Microsoft.EntityFrameworkCore;
using Products.Application.Interfaces;
using Products.Domain.Entities;
using Products.Infrastructure.Data;

namespace Products.Infrastructure.Repositories;

public sealed class ProductRepository(ApplicationDbContext context)
    : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await context.Products.AsNoTracking().ToListAsync(cancellationToken);
}
```

الـ`IProductRepository` بيقول **إيه المطلوب**، و`ProductRepository` بيقول **هننفذه إزاي**. ده تطبيق لفكرة عكس الاعتماد: الـApplication يحدد العقد، والـInfrastructure تنفذه.

#### 🔵 `Products.API` — بوابة HTTP

فيه Controllers وإعدادات تشغيل التطبيق والـmiddleware والـconfiguration. دوره يستقبل HTTP، ينادي حالة الاستخدام، ويرجع HTTP response؛ ما يحطش فيه شغل SQL أو قواعد العمل.

```csharp
using Microsoft.AspNetCore.Mvc;
using Products.Application.Products.GetProducts;

namespace Products.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(GetProductsQuery query) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> Get(
        CancellationToken cancellationToken)
    {
        var products = await query.ExecuteAsync(cancellationToken);
        return Ok(products);
    }
}
```

> [!note] تنبيه للكود
> الأمثلة بتوضح مكان المسؤولية وشكل التواصل، وهي أساس تعليمي. في مشروع حقيقي أضف معالجة أخطاء وتحقق مدخلات وتسجيلًا واختبارات حسب احتياجك. الـDTO في الـController يحتاج `using Products.Application.DTOs;`.

## 4. Project References — مين بيعمل Reference لمين؟

| المشروع | References | السبب |
|---|---|---|
| `Products.API` | Application + Infrastructure | ينادي حالات الاستخدام ويسجل خدمات البنية التحتية عند التشغيل |
| `Products.Application` | Domain | حالات الاستخدام تتعامل مع مفاهيم وقواعد النظام |
| `Products.Infrastructure` | Application + Domain | ينفذ عقود Application ويستخدم كيانات Domain |
| `Products.Domain` | لا شيء من مشاريعنا | يفضل مستقلًا عن التفاصيل الخارجية |

```mermaid
flowchart BT
    API["🔵 Products.API"] --> APP["🟢 Products.Application"]
    API --> INF["🟣 Products.Infrastructure"]
    APP --> DOM["🟠 Products.Domain"]
    INF --> APP
    INF --> DOM
    classDef api fill:#2563eb,color:#fff,stroke:#1d4ed8
    classDef app fill:#16a34a,color:#fff,stroke:#15803d
    classDef dom fill:#ea580c,color:#fff,stroke:#c2410c
    classDef inf fill:#9333ea,color:#fff,stroke:#7e22ce
    class API api
    class APP app
    class DOM dom
    class INF inf
```

```text
API ───────────────► Application ─────► Domain
 │                       ▲
 └────► Infrastructure ───┘
              └──────────────────────► Domain
```

## 5. Dependency Injection والتوصيل وقت التشغيل

الـApplication بيعرف `IProductRepository`، لكن مش بيعمل `new ProductRepository()` بنفسه. عند بدء التشغيل بنسجل إن العقد ده يقابله التنفيذ الموجود في Infrastructure.

**`Products.Infrastructure/DependencyInjection.cs`:**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Products.Application.Interfaces;
using Products.Infrastructure.Data;
using Products.Infrastructure.Repositories;

namespace Products.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IProductRepository, ProductRepository>();
        return services;
    }
}
```

**`Products.Application/DependencyInjection.cs`:**

```csharp
using Microsoft.Extensions.DependencyInjection;
using Products.Application.Products.GetProducts;

namespace Products.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetProductsQuery>();
        return services;
    }
}
```

**`Products.API/Program.cs`:**

```csharp
using Products.Application;
using Products.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();
app.MapControllers();
app.Run();
```

معنى `AddScoped<IProductRepository, ProductRepository>()`: كل مرة خدمة في الطلب تحتاج `IProductRepository`، الـDI يحقن لها `ProductRepository` المناسب ضمن عمر الـscope (عادةً عمر HTTP request).

> [!important] مكان إعداد قاعدة البيانات
> connection string بيتحط في `appsettings.json` أو مصدر إعدادات آمن، ومش بيتكتب كقيمة ثابتة جوه الكود أو يتسرب للـsource control.

## 6. رحلة طلب `GET /api/products`

```mermaid
sequenceDiagram
    autonumber
    actor User as المستخدم
    participant API as 🔵 API / Controller
    participant App as 🟢 Application / Query
    participant Repo as 🟣 ProductRepository
    participant DB as قاعدة البيانات
    User->>API: GET /api/products
    API->>App: ExecuteAsync()
    App->>Repo: GetAllAsync()
    Repo->>DB: EF Core query
    DB-->>Repo: المنتجات
    Repo-->>App: List<Product>
    App-->>API: List<ProductDto>
    API-->>User: 200 OK + JSON
```

بالترتيب: الـController يستقبل الطلب → الـQuery ينفذ الـUse Case → يطلب البيانات من العقد → الـRepository يقرأها من قاعدة البيانات → الـApplication يحولها لـDTO → الـAPI يرجع `200 OK` وJSON.

الـDomain بيدعم الـApplication والـInfrastructure بالكيانات والقواعد، لكنه مش لازم يظهر كخطوة منفصلة في كل رحلة Request.

## 7. مقارنة سريعة

| Three-Tier | Clean Architecture في المثال |
|---|---|
| Presentation | `Products.API` |
| Business Logic | متوزعة بوضوح بين `Application` (Use Cases) و`Domain` (قواعد وقلب النظام) |
| Data Access | `Products.Infrastructure` |
| تقسيم معروف حسب الطبقات | تقسيم مسؤوليات مع اتجاه اعتماد متحكم فيه نحو الداخل |
| ممكن تفضل بسيطة وفعالة لمشروع صغير | بتوضح الحدود والعقود وبتفيد أكتر مع نمو النظام |

Three-Tier مش غلط. الاختيار على حسب حجم المشروع واحتياجه؛ المهم تنظيم المسؤوليات وعدم ربط قلب النظام بتفاصيل التخزين أو العرض.

## 8. Low Coupling + High Cohesion

> [!quote] قاعدة سهلة تفتكرها
> **Good Architecture = Low Coupling + High Cohesion**

- **Low Coupling (ترابط قليل):** كل جزء يعتمد على الأجزاء التانية بأقل قدر، ويتواصل معاها عبر عقود واضحة.
- **High Cohesion (تماسك عالي):** كل جزء يجمع حاجات مرتبطة بنفس المسؤولية؛ مثلًا شغل HTTP في API وشغل قاعدة البيانات في Infrastructure.

الهدف مش إن التغيير ما يأثرش أبدًا على أي حاجة؛ الهدف إن التأثير يبقى محدود وواضح.

## 9. أتعلمها بالترتيب ده

1. افهم الـSolution والـProjects والـReferences في .NET.
2. افهم الفرق بين Controller وService/Use Case وRepository.
3. افهم Entity وDTO والفرق بينهم.
4. اعمل CRUD صغير للمنتجات، الأول وأنت فاهم رحلة كل Request.
5. اتعلم Dependency Injection و`AddScoped` و`Program.cs`.
6. بعد ما الصورة تثبت، اتعلم Validation ومعالجة الأخطاء والاختبارات، وبعدها CQRS أو MediatR لو المشروع محتاجهم.

> [!success] الخلاصة
> `API` يستقبل HTTP، و`Application` ينفذ المطلوب، و`Domain` يحفظ مفاهيم وقواعد النظام، و`Infrastructure` يتعامل مع EF Core وقاعدة البيانات. الاعتماد يتجه ناحية القلب، والـDI يوصل العقد بالتنفيذ.


<img width="1536" height="1024" alt="Clean Architecture ASP NET Core Cheat Sheet-1" src="https://github.com/user-attachments/assets/b2d8927c-7b39-489a-bb9d-9cabe288c106" />
