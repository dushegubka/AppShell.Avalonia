# Бенчмарки навигации AppShell

Стенд запускает настоящее окно Avalonia или Android Activity. Используйте Release
без отладчика. Оставляйте окно видимым, не меняйте масштаб и не запускайте
параллельно другие проверки. Команды PowerShell выполняются из корня решения.

## Быстрый запуск на Windows

```powershell
$project = 'tests/AppShell.Avalonia.Benchmarks'
dotnet run --project $project -c Release -- --smoke
dotnet run --project $project -c Release
```

Первый запуск проверяет работоспособность. Второй собирает статистику.
Путь к результатам выводится при завершении. Для явного выбора каталога
передайте после `--` параметр `--output <пустой-каталог>`.
Используйте только серии с непустым `complete.txt` и без `failed.txt`.

## Эмулятор Android x64

Для API 34 и выше используйте отдельное тестовое устройство.

```powershell
$project = 'tests/AppShell.Avalonia.Benchmarks'
$base = Join-Path $PWD "artifacts/benchmarks/android-$(Get-Date -Format yyyyMMdd-HHmmss)"
dotnet build $project -c Release -r android-x64 -p:AppShellBenchmarkAndroid=true --artifacts-path "$base"
```

APK находится в `$base/bin/AppShell.Avalonia.Benchmarks/release_android-x64/dev.appshell.benchmarks-Signed.apk`.
Установите его на эмулятор через `adb install -t` и запустите AppShell Benchmarks.
В режиме короткой проверки добавьте при сборке `-p:BenchmarkSmoke=true`.
После успешного завершения скопируйте результаты и удалите тестовый APK.
Если устройств несколько, укажите `adb -s <serial>` для каждой команды.

```powershell
$files = '/sdcard/Android/data/dev.appshell.benchmarks/files'
$run = (adb shell cat "$files/current.txt").Trim()
adb pull "$files/$run" "$base/$run"
```

## Чтение результатов

- `Native` использует TabControl, TabItem и NavigationPage. `ShellBaseTabs` применяет
  к AppShell шаблон TabControl из общей темы `ShellTheme`. `Shell` использует оформление
  AppShell. Анимации выключены. При сравнении результатов учитывайте смену базовой темы.
- `One` и `Eight` добавляют синхронные подписки. На Windows `OtherWindowIdle`
  и `OtherWindow` держат второе окно с отдельной сессией без подписок и с восемью подписками.
- Серия включает Push, Back, переключение раздела в обе стороны, отказ
  в переходе и отказ после `Task.Yield()`. Порядок режимов циклически сдвигается
  между раундами. В каждой серии 3 цикла прогрева и 8 измеряемых циклов.
- `navigation.csv` хранит время до завершения API в мкс и от программного
  нажатия до первого `Render` цели в мс. При отказе измеряется принудительная
  перерисовка исходной страницы после решения. Фактический вывод кадра на экран
  стенд не измеряет.
- `api_bytes` и `render_bytes` учитывают выделения UI-потока от начала вызова
  до каждой из двух точек. Интервалы перекрываются. `gc0` относится ко всему процессу.
  В `frames.csv` записаны интервалы между вызовами `RequestAnimationFrame`.
- `run.txt` содержит среду, архитектуру и MVID загруженной библиотеки.
  В `summary.csv` записаны p50 и p95 по ближайшему рангу. Для объединения
  запусков считайте перцентили из строк `navigation.csv` по режиму и операции.
  Сверяйте изменения с разбросом контрольной серии `Native`.
