# MicWidget

Небольшой WPF-виджет для Windows, показывающий состояние микрофона (включён/выключен) и позволяющий переключать mute через системный трей.

Фичи

- Индикация состояния микрофона (on/off).
- Переключение mute через иконку в трее.
- Поддержка настройки ресурсов иконок (PNG ? Icon).

Требования

- Windows 10/11 (проект использует WPF и системный трей).
- .NET 10 SDK
- Visual Studio 2022/2023 или `dotnet` CLI

Зависимости

- `NAudio` — доступ к аудиоустройствам (указан в `MicWidget.csproj`).
- `System.Drawing.Common` / `System.Drawing` может использоваться для конвертации PNG ? ICO при создании `NotifyIcon`.

Сборка и запуск

1. Через Visual Studio: откройте решение `MicWidget.sln` и запустите проект `MicWidget`.

2. Через командную строку/`dotnet`:

   ```bash
   dotnet build
   dotnet run --project MicWidget.csproj
   ```

Поведение

- При запуске приложение создаёт иконку в системном трее и отображает основное WPF-окно (если реализовано так в коде). Через трей можно управлять состоянием микрофона.

Иконки (если не отображаются)

Проект ожидает два файла: `res/on.png` и `res/off.png`.

Варианты обеспечения доступности иконок в рантайме:

- Copy to Output Directory
  - Поместите `on.png` и `off.png` в папку `res` в корне проекта.
  - В Visual Studio для каждого файла в свойствах установите `Copy to Output Directory = Copy if newer`.
  - Тогда в рантайме файлы будут доступны по пути `${AppDomain.CurrentDomain.BaseDirectory}/res/on.png`.

- Встраивание как Resource
  - Установите для файла `Build Action = Resource`.
  - Используйте pack URI: `pack://application:,,,/MicWidget;component/res/on.png`.
  - Пример загрузки ресурса: `System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/MicWidget;component/res/on.png"))`.

Примечание: текущая реализация сначала пытается загрузить файлы из выходной папки и при необходимости конвертирует PNG в Icon для `NotifyIcon`. Если вы используете встраивание, извлекайте поток ресурса через pack URI.

Отладка и распространённые проблемы

- Конфликт `Application` (CS0104): в проекте используются одновременно `System.Windows` (WPF) и `System.Windows.Forms`. Явно квалифицируйте вызовы, например: `System.Windows.Application.Current.Shutdown()` или `System.Windows.Forms.Application.DoEvents()`.
- Проблемы с иконкой в трее: убедитесь, что PNG корректны (разрешение, альфа-канал), и что файлы действительно копируются в выходную папку или встроены.
- Логи: используйте Debug вывод (`Debug.WriteLine`) при запуске в отладчике.
- Приложение должно запускаться под Windows — трей и NotifyIcon зависят от Windows API.

Вклад

Пулл-реквесты и issue приветствуются. Опишите баг или предлагаемое улучшение и добавьте минимальный пример/скриншот при необходимости.

Лицензия

MIT — свободно используйте и модифицируйте проект.