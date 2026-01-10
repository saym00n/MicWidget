# MicWidget

Короткое описание

MicWidget — маленький WPF-виджет для индикации состояния микрофона (вкл/выкл) и управления mute через трей.

Требования

- Windows (WPF + NotifyIcon использует Windows API)
- .NET 10 SDK
- Visual Studio 2022/2023 или `dotnet` CLI

Зависимости

- `NAudio` (используется для доступа к аудиоустройствам)
- System.Drawing (для конвертации PNG ? Icon для трая)

Сборка и запуск

1. Откройте решение `MicWidget.sln` в Visual Studio и запустите проект, или из папки проекта выполните:

   ```bash
   dotnet build
   dotnet run --project MicWidget.csproj
   ```

2. Приложение запускается как WPF-окно и создает иконку в системном трее.

Иконки (если не отображаются)

Проект ожидает два файла: `res/on.png` и `res/off.png`.
Варианты чтобы иконки отображались корректно:

- Копирование в выходную папку
  - Поместите `on.png` и `off.png` в папку `res` в корне проекта.
  - В Visual Studio для каждого файла в свойствах установите `Copy to Output Directory = Copy if newer`.
  - Тогда в runtime копии будут доступны по пути `${AppDomain.CurrentDomain.BaseDirectory}/res/on.png`.

- Встраивание как Resource
  - Поместите файлы в `res` и в свойствах файла установите `Build Action = Resource`.
  - В коде используйте корректный pack URI: `pack://application:,,,/MicWidget;component/res/on.png`.
  - Пример: `System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/MicWidget;component/res/on.png"))`.


Обратите внимание: в текущей реализации код пытается сначала загрузить файлы из выходной папки (Copy to Output) и преобразовать PNG в Icon для системного трея. Если вы используете встраивание как Resource, используйте pack URI и извлекайте поток ресурса.

Проблемы с конфликтом `Application` (CS0104)

В коде используются одновременно `System.Windows` (WPF) и `System.Windows.Forms`. Ссылка `Application` неоднозначна. Решается квалификацией:

- Явно используйте `System.Windows.Application` для WPF-вызовов (например `System.Windows.Application.GetResourceStream(...)` или `System.Windows.Application.Current.Shutdown()`).


Примечания по отладке

- Для корректной работы трая приложение должно быть запущено в Windows (хотя сборка возможна на других ОС).
- Если иконка в трее не обновляется, проверьте, что PNG файлы корректны (формат, альфа-канал) и что код получает непревзошедший буфер изображений.
- Логи ошибок пишутся в Debug вывод (`Debug.WriteLine`). Запустите приложение в отладчике, чтобы увидеть сообщения.


Лицензия

MIT — используйте и изменяйте как требуется.