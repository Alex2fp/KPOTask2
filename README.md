# Отчёт

## Реализованный функционал

1. Создание, редактирование и удаление счетов, категорий и операций.  
2. Аналитика: подсчёт суммарного дохода и расходов за выбранный период, группировка по категориям. Реализован расчёт времени выполнения операций.  
3. Возможность пересчёта баланса в случае выявленного несоответствия.  
4. Импорт и экспорт данных в форматах **CSV**, **JSON** и **YAML**.  

**Дополнительная функциональность:**
- Импорт JSON поддерживает обе схемы:
  - по именам (`account`, `category`);
  - по идентификаторам (`accountId`, `categoryId`).

---

## Принципы SOLID и GRASP

### **SOLID**

- **Single Responsibility:**  
  `InMemoryFinanceRepository` — хранение данных;  
  `AnalyticsService` — расчёты;  
  `FinanceDataImporter` и наследники — парсинг форматов;  
  `FinanceDataImportService` — оркестрация импорта;  
  `FinanceFacade` — сценарии верхнего уровня.  

- **Open/Closed:**  
  Добавление новых форматов импорта и экспорта возможно без изменения существующих классов.  

- **Liskov Substitution:**  
  Импортёры CSV/JSON/YAML взаимозаменяемы через базовый класс.  

- **Interface Segregation:**  
  Используются специализированные интерфейсы `IFinanceRepository`, `IAnalyticsService`, `IFinanceDataImportService`.  

- **Dependency Inversion:**  
  Зависимости внедряются по интерфейсам, сборка выполняется в `Program.cs`.

---

### **GRASP**

- **Controller:**  
  `FinanceFacade` координирует пользовательские сценарии.  

- **Creator:**  
  Репозиторий создаёт доменные объекты, `CommandFactory` — команды.  

- **Low Coupling / High Cohesion:**  
  Модули импорта, аналитики и экспорта изолированы и высоко связаны внутри себя.  

- **Polymorphism:**  
  Выбор импортёра и экспортёра осуществляется по абстракциям.  

- **Pure Fabrication:**  
  Классы `FinanceDataImportService`, `AnalyticsTimingDecorator` — искусственные сущности для разделения обязанностей.  

- **Indirection:**  
  `FinanceDataImporterFactory` отделяет клиентов от конкретных реализаций.  

- **Protected Variations:**  
  Форматы данных изолированы в импортёрах и фабрике, что защищает код от изменений.

---

## Паттерны GoF

- **Facade** — `FinanceFacade`: единая точка входа для пользовательского интерфейса, скрывающая детали работы репозитория, аналитики и импорта.  
- **Command** — `RecalculateBalanceCommand`, `CommandFactory`: пересчёт баланса инкапсулирован в отдельную команду.  
- **Decorator** — `AnalyticsTimingDecorator`: добавляет измерение времени выполнения аналитики.  
- **Template Method** — `FinanceDataImporter`: определяет общий алгоритм импорта, конкретные форматы переопределяют парсинг.  
- **Factory** — `FinanceDataImporterFactory`: выбирает подходящий импортёр по расширению файла.  
- **Visitor** — экспортёры на основе `CollectingExportVisitor` формируют различные форматы вывода.

---

## Инструкция по запуску

```bash
dotnet run --project HSEBankFinal/FinanceApp.csproj
