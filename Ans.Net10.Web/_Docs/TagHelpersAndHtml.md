# Tag Helpers и HTML-билдеры

Библиотека `Ans.Net10.Web` предоставляет набор Razor Tag Helpers и низкоуровневых построителей HTML-разметки (`TagBuilderExt`, `TagStyler`), ориентированных на Bootstrap 5, строгую типизацию путей ресурсов и защиту от XSS.

---

## 1. Пагинация (`<ans-pagination>`)

Тег-хелпер `AnsPaginationTagHelper` генерирует разметку постраничной навигации Bootstrap 5 (`<nav aria-label="Page navigation"><ul class="pagination ...">`). Если общее число страниц `<= 1`, компонент автоматически подавляет вывод (`SuppressOutput`).

```html
<!-- Режим 1: явный шаблон URL -->
<ans-pagination model="@Model.Pagination" url-template="/catalog/page-{0}" />

<!-- Режим 2: автоматическая подстановка ?page=N с сохранением текущих query-параметров -->
<ans-pagination model="@Model.Pagination" />
```

### Особенности работы
* Для первой страницы (`page == 1`) параметр `?page=1` автоматически удаляется из строки запроса, предотвращая появление дублей URL для поисковых систем.
* Все существующие параметры фильтрации и поиска (например, `?q=test`) сохраняются при переходах между страницами.
* Автоматически отображаются кнопки навигации `«` / `»`, активная страница (`active`) и многоточия (`...`) при большом количестве страниц.

---

## 2. Расширения ссылок (`<a>`) и изображений (`<img>`)

### Умные ссылки (`Exts_ATagHelper`)

Расширяет стандартный тег `<a>` поддержкой семантических маршрутов, ресурсов и `mailto:`-ссылок:

```html
<!-- Автоматическая mailto:-ссылка с itemprop="email" и подстановкой текста при пустом теле тега -->
<a href-email="info@example.org"></a>

<!-- Ссылки по уровням карты сайта (с учётом PathBase) -->
<a href-site="about/contacts">Контакты</a>
<a href-node="archive">Архив раздела</a>
<a href-page="details">Подробнее</a>

<!-- Ссылки на статические ресурсы разделов (/content/...) -->
<a href-site-res="docs/report.pdf">Скачать отчёт</a>
<a href-node-res="regulations.pdf">Положение</a>
```

* При передаче некорректного формата email выводится диагностическая заглушка `<em>{ERROR EMAIL FORMAT}</em>`.
* Относительные пути принудительно нормализуются от корня приложения, блокируя опасные схемы (`javascript:`).

### Изображения ресурсов (`ImgTagHelper`)

Позволяет указывать относительный путь к изображению в каталоге ресурсов сайта, узла или страницы без ручного формирования `/content/...`:

```html
<img src-site-res="images/logo.svg" class="img-fluid" alt="Логотип" />
<img src-node-res="banner.png" alt="Баннер раздела" />
<img src-page-res="photo-01.jpg" alt="Фотография" />
```

---

## 3. Контейнеры разметки и контроль доступа

| Тег-хелпер | Назначение |
| :--- | :--- |
| **`<site-container>`** | Оборачивает содержимое в `<div>` с классами из `Current.Site.ContainerClasses`. |
| **`<node-container>`** | Оборачивает содержимое в `<div>` с классами из `Current.Node.ContainerClasses`. |
| **`<page-container>`** | Оборачивает содержимое в `<div>` с классами из `Current.Page.ContainerClasses`. |
| **`<net-admin-container>`** | Отображает содержимое **только** для клиентов из административных подсетей (`Current.Network.IsAdmin`). |

```html
<!-- Блок виден только администраторам (по умолчанию подсвечивается классом bg-warning-subtle) -->
<net-admin-container>
    <p>Служебная информация для администратора</p>
</net-admin-container>

<!-- Вывод для администраторов без обёрточного <div> -->
<net-admin-container free="true">
    <span class="badge text-bg-warning">Admin Mode</span>
</net-admin-container>
```

---

## 4. Формы, диагностика и генераторы текста

* **`<input-hidden for="Filter.RecordId" />`** (`InputHiddenTagHelper`) — генерирует `<input type="hidden">` по `ModelExpression` (`id`, `name`, `value`). Если атрибут `for` не указан, выбрасывает `InvalidOperationException` для раннего выявления ошибок в разметке.
* **`<info-display />`** (`InfoDisplayTagHelper`) — выводит диагностический индикатор активного брейкпоинта Bootstrap 5 (`XS`, `SM`, `MD`, `LG`, `XL`, `XXL`) для отладки адаптивной вёрстки.
* **`<info-version />`** (`InfoVersionTagHelper`) — выводит название и версию сборки библиотеки.
* **`<sample-ru />`**, **`<sample-ru-small />`**, **`<sample-ru-smaller />`** — генерируют типографский текст-заполнитель на русском языке разного объёма для прототипирования макетов.

---

## 5. Низкоуровневые построители (`TagBuilderExt` и `TagStyler`)

Для программной генерации HTML-тегов в C#-коде и хелперах используются обёртки `TagBuilderExt` и `TagStyler`:

```csharp
var styler1 = new TagStyler();
styler1.Classes.Append("card shadow-sm");
styler1.Styles.Append("color: red");

var tag1 = new TagBuilderExt("div", TagRenderMode.Normal);
tag1.Apply("p-3", "margin: 0", "data-id=10");
tag1.ExpandClassAttribute("border-0");
tag1.ExpandStyleAttribute("background: #fff");

var html1 = tag1.ToHtml();
```

* **`_StylerTagHelper`** позволяет передавать готовый объект `TagStyler` напрямую в любой HTML-тег через атрибут `styler="@styler1"`, автоматически объединяя его классы и стили со штатными атрибутами `class` и `style`.
* Метод расширения **`TagHelperOutput.AddAttributeIfPresent(...)`** безопасно добавляет HTML-атрибут только при наличии непустых значений, автоматически отфильтровывая пробелы и `null`.
