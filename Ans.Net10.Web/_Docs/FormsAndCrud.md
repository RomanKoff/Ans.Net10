# Формы, валидация и CRUD-контроллеры

Библиотека `Ans.Net10.Web` автоматизирует рутинные задачи при работе с пользовательскими формами, валидацией входных моделей, постраничными выборками и стандартными операциями создания, чтения, обновления и удаления (CRUD).

---

## 1. Автоматическая валидация форм (`AnsFormsValidationFilter`)

Фильтр действий `AnsFormsValidationFilter` выполняет централизованную проверку DTO и моделей форм до передачи управления в метод контроллера:

1. **Повторная валидация и рекурсивный обход:** проверяет свойства модели (включая вложенные объекты) по атрибутам `DataAnnotations` и кастомным правилам, заполняя `ModelState`.
2. **Унифицированный JSON-ответ при ошибках:** если `ModelState` содержит ошибки и запрос обрабатывается контроллером (`ControllerBase`), фильтр прерывает выполнение конвейера и возвращает стандартизированный ответ об ошибке через `controller.GetErrorApiResult(...)` с перечнем всех проблемных полей.

### Подключение фильтра

Фильтр можно применить точечно к контроллеру или действию через атрибут `[ServiceFilter(typeof(AnsFormsValidationFilter))]` либо зарегистрировать глобально для всех API-контроллеров:

```csharp
[ApiController]
[Route("api/v1/[controller]")]
[ServiceFilter(typeof(AnsFormsValidationFilter))]
public class FeedbackController : ControllerBase
{
    [HttpPost]
    public IActionResult Submit([FromBody] FeedbackDto model)
    {
        // Сюда управление дойдёт только при полностью валидном ModelState
        return Ok(new { status = "accepted" });
    }
}
```

---

## 2. Постраничная выборка (`GetPaginatedListAsync`)

Для формирования списков с пагинацией и сортировкой в EF Core предоставляется метод расширения `IQueryable<T>.GetPaginatedListAsync(...)` (в связке с `PaginationHelper` и `PaginatedDataModel<T>` из `Ans.Net10.Common`):

```csharp
var paginated1 = await dbContext.Articles
    .Where(x => x.IsPublished)
    .GetPaginatedListAsync(
        page: page,
        itemsOnPage: 20,
        defaultOrder: "PublishedAt desc",
        cancellationToken: cancellationToken);
```

Возвращаемая модель `PaginatedDataModel<T>` содержит:
* `Items` — элементы текущей страницы;
* `Pagination` — готовый объект `PaginationModel`, который напрямую передаётся в компонент `<ans-pagination model="@Model.Pagination" />`.

---

## 3. Базовые CRUD-контроллеры

Для типовых справочников и иерархических сущностей библиотека предоставляет базовые абстрактные контроллеры в пространстве имён `Ans.Net10.Web.Crud`:

| Базовый класс | Назначение |
| :--- | :--- |
| **`__CrudController_Base`** | Общая инфраструктура CRUD: разрешение заголовков сущности (`CrudFace`), формирование ссылок возврата, обработка ошибок и унифицированные ответы API. |
| **`_CrudMasterController_Proto`** | Базовый контроллер для корневых (самостоятельных) сущностей с поддержкой списка, просмотра карточки, создания, редактирования и удаления. |
| **`_CrudSlaveController_Proto`** | Базовый контроллер для дочерних (подчинённых) сущностей, привязанных к идентификатору родительской записи (`masterId`). |

### Декларативная авторизация действий (`ActionAccessAttribute` и `ClaimRequirementAttribute`)

Контроль прав доступа на уровне отдельных действий CRUD реализуется через атрибуты и DSL-правила `MvcAccessHelper` / `ActionClaimsHelper`:

```csharp
[Authorize]
public class ArticlesController : Controller
{
    [HttpGet]
    [ClaimRequirement("articles", "read")]
    public IActionResult Index() => View();

    [HttpPost]
    [ClaimRequirement("articles", "write,admin")]
    public IActionResult Edit(ArticleEditModel model) => RedirectToAction(nameof(Index));
}
```

* Поддерживаются логические комбинации прав (`"read"` — наличие конкретного права, `"write,admin"` — наличие хотя бы одного из перечисленных прав).
* В Razor-представлениях проверку прав текущего пользователя удобно выполнять через `User.HasActionClaim("articles", "write")` для скрытия недоступных кнопок редактирования и удаления.

---

## 4. Вспомогательные компоненты форм (`Ans.Net10.Web.Forms`)

* **`FormHelper` / `SuppForms`** — генерация полей форм с автоматической привязкой подписей, подсказок и сообщений валидации из `FormResources`.
* **`DictHtml` / `SelectInputsHtml` / `HiddenInputsHtml`** — построители выпадающих списков (`<select>`), радиокнопок и скрытых полей из словарей `DictString` / `DictInt` и `RegistryList`.
* **`Exts_IFormFile`** — безопасная проверка расширений, MIME-типов и размеров загружаемых файлов, а также сохранение на диск с генерацией уникальных имён.
