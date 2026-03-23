# Лабораторная работа 3: Directory Scanner

## Описание задачи

Графическая утилита на WPF для анализа размеров файлов и каталогов внутри выбранной директории. Сканирование выполняется в многопоточном режиме. Результат отображается в TreeView с иконками, размерами в байтах и процентами относительно родительского каталога.

---

## Структура проекта (3 проекта в solution)

```
DirectoryScanner.sln
|
|-- DirectoryScanner.Backend/          <-- Библиотека (бизнес-логика)
|   |-- DirectoryScanner.Backend.csproj    (net8.0, class library)
|   |-- DirectoryScanner.cs                (главный класс сканера)
|   |-- DirectoryNode.cs                   (модель каталога)
|   |-- FileNode.cs                        (модель файла)
|
|-- DirectoryScanner.Tests/            <-- Модульные тесты
|   |-- DirectoryScanner.Tests.csproj      (net8.0, xUnit)
|   |-- DirectoryScannerTests.cs           (5 тестов, включая corner-кейсы)
|
|-- DirectoryScanner.UI/              <-- WPF-приложение
    |-- DirectoryScanner.UI.csproj         (net8.0-windows, WPF)
    |-- App.xaml / App.xaml.cs             (точка входа, DataTemplate-маппинги)
    |-- MainWindow.xaml / MainWindow.xaml.cs (главное окно)
    |-- AssemblyInfo.cs
    |
    |-- Core/                              (инфраструктура MVVM)
    |   |-- ObservableObject.cs            (базовый класс: INotifyPropertyChanged)
    |   |-- RelayCommand.cs                (реализация ICommand)
    |
    |-- MVVM/
    |   |-- ViewModels/
    |   |   |-- MainViewModel.cs           (управление навигацией и окном)
    |   |   |-- DirectoryScannerViewModel.cs (логика сканирования для UI)
    |   |   |-- DirectoryNodeViewModel.cs  (обертка DirectoryNode для TreeView)
    |   |   |-- FileNodeViewModel.cs       (обертка FileNode для TreeView)
    |   |
    |   |-- Views/
    |       |-- DirectoryScannerView.xaml/.cs (UI сканера с TreeView и кнопками)
    |
    |-- Resources/
    |   |-- StatResources.xaml             (статические ресурсы: иконки)
    |   |-- Icons/                         (иконка приложения)
    |   |-- Images/                        (close.png, minimize.png, folder.png, file.png, ...)
    |
    |-- Style/
        |-- UIColors.xaml                  (цветовая палитра)
        |-- CustomComponents/
            |-- InViewButton.xaml          (стиль кнопок внутри view)
            |-- LeftMenuButtonTheme.xaml   (стиль кнопок левого меню)
            |-- TopMenuButtonTheme.xaml    (стиль кнопок верхней панели)
```

---

## Как устроен Backend (DirectoryScanner.Backend)

### Модели данных

**FileNode** (`FileNode.cs`) -- неизменяемая модель файла:
- `Name` -- имя файла
- `Size` -- размер в байтах

**DirectoryNode** (`DirectoryNode.cs`) -- модель каталога:
- `Name` -- имя каталога (извлекается из полного пути через `Path.GetFileName`)
- `FullPath` -- полный путь
- `Files` -- список `FileNode` (файлы непосредственно в этом каталоге)
- `Subdirectories` -- список `DirectoryNode` (вложенные каталоги)
- `Parent` -- ссылка на родительский каталог
- `FileSize` -- суммарный размер файлов **только этого** каталога (без вложенных)
- `TotalSize` -- полный размер каталога (с учетом всех вложенных каталогов), вычисляется отдельно после сканирования

### Главный класс: DirectoryScanner (`DirectoryScanner.cs`)

#### Конструктор

```csharp
public DirectoryScanner(int maxThreads = 0)
```

- Принимает количество worker-потоков. Если 0 -- используется `Environment.ProcessorCount`.
- Если отрицательное число -- бросает `ArgumentOutOfRangeException`.
- Ограничение потоков задается **без** `ThreadPool.SetMaxThreads` (запрещено по условию). Вместо этого просто создается фиксированное количество `Task`.

#### Метод Scan -- два этапа

```csharp
public DirectoryNode Scan(string rootPath, CancellationToken cancellationToken)
```

**Этап 1: Многопоточный обход каталогов (строки 16-69)**

Используется паттерн "producer-consumer" с `ConcurrentQueue<DirectoryNode>`:

1. Корневой каталог добавляется в очередь.
2. Создается `CountdownEvent(1)` -- счетчик необработанных задач.
3. Запускается ровно `_maxThreads` воркеров через `Task.Run`.
4. Каждый воркер в цикле:
   - Пытается взять каталог из очереди (`TryDequeue`)
   - Если успешно -- обрабатывает его через `ProcessDirectory`, затем вызывает `countdown.Signal()`
   - Если очередь пуста и `countdown.IsSet` (все задачи завершены) -- выходит из цикла
   - Если очередь пуста, но задачи еще есть -- делает `SpinWait` (активное ожидание без блокировки потока)
5. Основной поток ждет через `countdown.Wait(cancellationToken)`.

**Почему поток НЕ ждет вложенные каталоги (ключевое требование):**

Метод `ProcessDirectory` только:
- Считает размеры файлов в текущем каталоге (`dir.FileSize += file.Length`)
- Ставит вложенные каталоги в очередь (`queue.Enqueue(subDirNode)`) и увеличивает счетчик (`countdown.AddCount(1)`)
- **Не ждет** результатов обработки вложенных каталогов

Это предотвращает deadlock: если бы каждый поток ждал завершения обработки вложенных каталогов, то при ограничении потоков (например, 2 потока при вложенности 10) все потоки заблокировались бы, ожидая друг друга.

**Этап 2: Перерасчет размеров (строка 71)**

```csharp
CalcDirSize(root);
```

После того как **все** файлы посчитаны (этап 1 завершен), выполняется рекурсивный обход дерева снизу вверх:

```csharp
node.TotalSize = node.FileSize + node.Subdirectories.Sum(d => d.TotalSize);
```

Это отдельный однопоточный проход -- выполняется уже после завершения всех воркеров, поэтому гонка данных невозможна.

#### Обработка символических ссылок

В `ProcessDirectory` (строка 94):

```csharp
if (entry.LinkTarget != null)
    continue;
```

Используется свойство `FileSystemInfo.LinkTarget`. Если оно не `null` -- значит это символическая ссылка, и она пропускается. Это предотвращает:
- Бесконечную рекурсию (ссылка на родительский каталог)
- Двойной подсчет размера

#### Обработка ошибок доступа

```csharp
catch (UnauthorizedAccessException) { }
```

Каталоги без прав доступа просто пропускаются.

#### Отмена сканирования (CancellationToken)

- Проверяется в начале `ProcessDirectory` и внутри цикла обхода файлов
- Проверяется в цикле каждого воркера (`while (!cancellationToken.IsCancellationRequested)`)
- При отмене `countdown.Wait` бросает `OperationCanceledException`, который перехватывается
- После отмены **все равно** вызывается `CalcDirSize(root)` -- поэтому частично собранные данные корректно отображаются

---

## Как устроен UI (DirectoryScanner.UI)

### Паттерн MVVM

```
View (XAML)  <-->  ViewModel (C#)  <-->  Model (Backend)
     ^                  ^                      ^
     |                  |                      |
 Привязка данных   ObservableObject      DirectoryNode
 (Data Binding)    INotifyPropertyChanged FileNode
                   ICommand (RelayCommand)
```

### Инфраструктура MVVM (папка Core/)

**ObservableObject** (`ObservableObject.cs`):
- Базовый класс для всех ViewModel
- Реализует `INotifyPropertyChanged`
- Метод `OnPropertyChanged` с `[CallerMemberName]` -- автоматически подставляет имя свойства

**RelayCommand** (`RelayCommand.cs`):
- Реализация `ICommand` для привязки команд из XAML
- Принимает `Action<object>` (execute) и опциональный `Func<object, bool>` (canExecute)
- `CanExecuteChanged` подписан на `CommandManager.RequerySuggested` -- WPF автоматически переопрашивает доступность команды

### ViewModel-ы

**MainViewModel** (`MainViewModel.cs`):
- Содержит `DirectoryScannerVm` и `CurrentView`
- Команды `MinimizeWindowCommand` / `CloseWindowCommand` для управления окном
- `CurrentView` привязан к `ContentControl` в `MainWindow.xaml` -- при смене значения WPF автоматически подбирает DataTemplate из `App.xaml`

**DirectoryScannerViewModel** (`DirectoryScannerViewModel.cs`):
- Основная логика взаимодействия UI с Backend
- `SelectAndStartCommand` -- открывает диалог выбора папки (`CommonOpenFileDialog` из WindowsAPICodePack), запускает сканирование
- `CancelCommand` -- вызывает `_cts.Cancel()`
- Сканирование выполняется через `await Task.Run(...)` -- UI-поток не блокируется
- После завершения (или отмены) результат оборачивается в `DirectoryNodeViewModel` и присваивается `RootNode`

**Зачем async/await:** `SelectAndStart` помечен как `async Task`, внутри используется `await Task.Run(...)`. Это нужно чтобы:
1. Не блокировать UI-поток во время сканирования (UI остается отзывчивым, кнопка "Cancel" работает)
2. После завершения `Task.Run` продолжение (`RootNode = ...`) выполняется в UI-потоке благодаря `SynchronizationContext` WPF -- можно безопасно обновлять привязанные свойства

**DirectoryNodeViewModel** (`DirectoryNodeViewModel.cs`):
- Оборачивает `DirectoryNode` из Backend
- Содержит `Children` (`ObservableCollection<ObservableObject>`) -- смешанная коллекция из `FileNodeViewModel` и `DirectoryNodeViewModel`
- Вычисляет `Percentage` -- процент от `TotalSize` родителя
- Форматирует `SizeText` (например, "1,000 bytes") и `PercentageText` (например, "45.23%")

**FileNodeViewModel** (`FileNodeViewModel.cs`):
- Оборачивает `FileNode` из Backend
- Вычисляет `Percentage` от `TotalSize` родительского каталога
- Форматирует `SizeText` и `PercentageText`

### View (XAML)

**MainWindow.xaml:**
- Безрамочное окно (`WindowStyle="None"`) с градиентным фоном и скругленными углами
- Левая панель -- навигация (RadioButton "Scanner")
- Верхняя панель -- кнопки свернуть/закрыть с кастомными иконками
- `ContentControl` привязан к `CurrentView` -- отображает текущую View
- Горячие клавиши: ESC (закрыть), Ctrl+M (свернуть)
- Drag-to-move через `MouseDown="DragWindow"`

**DirectoryScannerView.xaml:**
- `TreeView` с привязкой `ItemsSource="{Binding RootNode.Children}"`
- Два шаблона данных:
  - `HierarchicalDataTemplate` для `DirectoryNodeViewModel` -- рекурсивный (ItemsSource привязан к Children), показывает иконку папки, имя, размер, процент
  - `DataTemplate` для `FileNodeViewModel` -- листовой элемент, показывает иконку файла, имя, размер, процент
- Две кнопки внизу: "Select directory and start scan" и "Cancel"

**App.xaml:**
- Регистрирует DataTemplate-маппинги: ViewModel -> View
- Подключает все словари ресурсов (цвета, стили кнопок, иконки)

---

## Как устроены тесты (DirectoryScanner.Tests)

Используется **xUnit** с паттерном Arrange-Act-Assert. Тесты создают временные директории, запускают сканер и проверяют результат.

### Тест 1: Scan_EmptyDirectory_ReturnValidStructure
- **Что проверяет:** пустая директория
- **Ожидание:** `Files` пуст, `Subdirectories` пуст, `TotalSize == 0`

### Тест 2: Scan_DirectoryWithFiles_ReturnCorrectSize (Theory)
- **Что проверяет:** директория с двумя файлами
- **Параметры:** 3 набора строк разной длины (InlineData)
- **Ожидание:** `Files.Count == 2`, `TotalSize == сумма длин строк`

### Тест 3: Scan_NestedDirectories_ReturnWithCorrectNesting (Theory)
- **Что проверяет:** вложенная структура (корень + поддиректория, в каждой по файлу)
- **Ожидание:** корректная иерархия, TotalSize корня включает вложенный каталог, TotalSize вложенного -- только свой файл

### Тест 4: Scan_DifferentWorkerCounts_ReturnCorrectResults (Theory + MemberData)
- **Что проверяет:** corner-кейсы по количеству воркеров
- **Параметры:** `1`, `2 * Environment.ProcessorCount`, `100`
- **Структура:** корень с двумя подкаталогами, один из них с вложенным
- **Ожидание:** результат одинаково корректен при любом количестве воркеров
- **Зачем:** при 1 воркере -- один поток обрабатывает все; при 100 -- большинство воркеров простаивают. Результат должен быть идентичным.

### Тест 5: Scan_Cancellation_ReturnPartialResults (Theory)
- **Что проверяет:** отмена сканирования
- **Параметры:** 25, 50, 100 файлов
- **Механизм:** `cts.CancelAfter(1)` -- отмена через 1 мс
- **Ожидание:** `Files.Count <= numOfFiles` и `TotalSize <= максимально возможный` -- частичные результаты

---

## Соответствие требованиям задания

| Требование | Как реализовано |
|---|---|
| WPF + TreeView | `DirectoryScannerView.xaml` с `HierarchicalDataTemplate` |
| Разные иконки для файлов и папок | `StaticResource Directory` и `StaticResource File` в шаблонах |
| Размер в байтах и % | `SizeText` и `PercentageText` во ViewModel-ах |
| MVVM | `ObservableObject` (INotifyPropertyChanged), `RelayCommand` (ICommand) |
| Многопоточность через пул потоков | `Task.Run` с фиксированным числом воркеров |
| ConcurrentQueue | `ConcurrentQueue<DirectoryNode>` в `Scan()` |
| Ограничение потоков без ThreadPool.SetMaxThreads | Создается ровно `_maxThreads` задач (Task) |
| Поток НЕ ждет вложенные каталоги | `ProcessDirectory` только ставит в очередь, не ждет |
| Перерасчет размеров отдельно | `CalcDirSize(root)` вызывается после завершения всех воркеров |
| Символические ссылки | `entry.LinkTarget != null` -> `continue` |
| CancellationToken + отмена в UI | `CancellationTokenSource`, кнопка "Cancel", частичные результаты |
| 3 проекта (библиотека, тесты, UI) | Backend, Tests, UI |
| Юнит-тесты на corner-кейсы (1, 2*CPU, 100 воркеров) | `Scan_DifferentWorkerCounts_ReturnCorrectResults` с MemberData |
| Потокобезопасные структуры данных | `ConcurrentQueue`, `CountdownEvent` |

---

## Ключевые решения и аргументация

### Почему Task.Run, а не SemaphoreSlim

В задании предлагается семафор для ограничения потоков. В данном решении выбран другой подход: создается фиксированное количество `Task` (воркеров), каждый из которых в цикле берет задачи из `ConcurrentQueue`. Это эквивалентно ограничению через семафор, но проще в реализации -- не нужно управлять входом/выходом из критической секции.

### Почему async/await в ViewModel

`DirectoryScannerViewModel.SelectAndStart()` использует `async/await` для того, чтобы:
1. UI-поток не блокировался во время сканирования
2. После завершения `Task.Run` обновление `RootNode` происходило в UI-потоке (через `SynchronizationContext`)
3. Кнопка "Cancel" оставалась доступной во время сканирования

Без `async/await` пришлось бы вручную использовать `Dispatcher.Invoke` для обновления UI-привязок из фонового потока.

### Почему CountdownEvent, а не ожидание Task-ов

`CountdownEvent` отслеживает количество каталогов, ожидающих обработки. Каждый поставленный в очередь каталог увеличивает счетчик (`AddCount`), каждый обработанный -- уменьшает (`Signal`). Когда счетчик достигает нуля -- все каталоги обработаны. Это проще, чем создавать отдельный `Task` на каждый каталог.

### Почему SpinWait

`SpinWait` используется когда воркер не нашел задачу в очереди, но работа еще не завершена. `SpinWait.SpinOnce()` сначала делает busy-wait (быстрое ожидание без переключения контекста), а после нескольких итераций начинает уступать процессор (`Thread.Yield`/`Thread.Sleep`). Это эффективнее, чем `Thread.Sleep(1)` или блокировка на мьютексе для короткого ожидания.
