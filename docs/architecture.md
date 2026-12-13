# Устройство CactiShop

Клиент использует MVVM и внедрение зависимостей. В рабочем режиме сервисы клиента обмениваются JSON с ASP.NET Core через HTTP. Контракты запросов и ответов находятся в CactiShop.Contracts. Сервер проверяет JWT, извлекает пользователя из токена и работает с PostgreSQL через EF Core. Режим Fake нужен для изолированных проверок интерфейса.

## Связи данных

```mermaid
erDiagram
  Roles ||--o{ Users : role
  Categories ||--o{ Products : category
  Users ||--o{ CartItems : owns
  Products ||--o{ CartItems : item
  Users ||--o{ Favorites : saves
  Products ||--o{ Favorites : item
  Users ||--o{ ProductReviews : writes
  Products ||--o{ ProductReviews : receives
  Users ||--o{ Orders : places
  OrderStatuses ||--o{ Orders : status
  OrderPoints o|--o{ Orders : pickup
  Orders ||--|{ OrderProducts : contains
  Products ||--o{ OrderProducts : item
```

Справочники вынесены в отдельные таблицы. В корзине и избранном ключ составляют идентификаторы пользователя и товара. У отзыва есть собственный ключ и уникальная пара пользователя и товара. Среднее вычисляется по текущим оценкам. Стоимость позиции хранит цену на момент оформления. Итог заказа вычисляется как сумма произведений цен и количеств. В БД хранится имя файла из wwwroot/image.

## Оформление заказа

```mermaid
sequenceDiagram
    actor Buyer as Покупатель
    participant UI as CartViewModel
    participant API as OrdersController
    participant DB as PostgreSQL
    Buyer->>UI: Выбор товаров и получения
    UI->>API: POST /api/orders
    API->>DB: Начало транзакции, чтение цен и ПВЗ
    alt Недостаточно товара или неверный способ получения
        API-->>UI: 400, заказ не создан
    else Допустимый заказ
        API->>DB: Уменьшить остатки при наличии
        alt Остатки изменились
            API-->>UI: 409, откат транзакции
        else Товары зарезервированы
            opt Оформление корзины
                API->>DB: Удалить купленные позиции корзины
            end
            API->>DB: Записать заказ и позиции, COMMIT
            API-->>UI: Номер заказа
        end
    end
```

## HTTP API

Тела запросов передаются в JSON. Для входа используются login и password, для регистрации нужен также confirmPassword. Защищённые запросы передают заголовок `Authorization: Bearer <JWT>`.

| Доступ | Метод и путь | Назначение |
|---|---|---|
| Все | POST /api/auth/register, /api/auth/login | Регистрация и вход |
| Все | GET /api/categories, /api/catalog, /api/catalog/{id} | Справочник, поиск, карточка и отзывы |
| После входа | GET /api/auth/me | Текущая учётная запись |
| После входа | PUT /api/catalog/{id}/reviews | Создать или обновить отзыв с полями rate от 1 до 5 и body до 2000 символов |
| После входа | GET /api/favorites, PUT и DELETE /api/favorites/{id} | Список, сохранение и удаление |
| После входа | GET и PATCH /api/cart, GET и DELETE /api/cart/{id} | Корзина, изменение productId и newQuantity |
| После входа | GET /api/orders/order-points | Существующие ПВЗ |
| После входа | POST и GET /api/orders | Оформление и история с параметром descending |
| Admin | POST /api/admin/catalog, POST и DELETE /api/admin/product | Создание, редактирование и снятие с продажи |
| Admin | POST /api/admin/upload-image | Изображение в multipart/form-data, поле image |
| Admin | POST, PUT, DELETE /api/admin/category и /api/admin/order-point | Категории и пункты выдачи |
| Admin | GET /api/admin/orders/all и /api/admin/order-statuses, PUT /api/admin/orders | Просмотр и смена статуса |
| Admin | GET и DELETE /api/admin/reviews | Список отзывов и удаление по reviewId |

Каталог принимает query, categoryId, minPrice и maxPrice. Параметр includeInactive доступен администратору. Пример отдельной покупки с самовывозом

```json
{"buyNow":true,"orderPointId":1,"orderProducts":[{"productId":1,"productQuantity":2}]}
```

Если buyNow равен true, допускается один вид товара, а корзина сохраняется. При сумме свыше 600 ₽ можно передать deliveryAddress вместо orderPointId. Стоимость вычисляет сервер. Примеры запросов и ожидаемых кодов ответа находятся в [интеграционном тесте](../tests/api.py).
