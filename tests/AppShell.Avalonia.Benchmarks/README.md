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

## Сравнение сборок

По умолчанию все проекты собираются со штатными настройками. Для проверки
[Runtime Async](https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/runtime-async)
импортируйте `RuntimeAsync.targets` только в экспериментальную сборку.
Он задаёт `runtime-async=on` только для библиотеки. Обе сборки используют
один и тот же исходный код стенда. У каждого варианта собственные `bin` и `obj`.

```powershell
$project = 'tests/AppShell.Avalonia.Benchmarks'
$targets = (Resolve-Path "$project/RuntimeAsync.targets").Path
$base = Join-Path $PWD "artifacts/benchmarks/$(Get-Date -Format yyyyMMdd-HHmmss)"
dotnet build $project -c Release --artifacts-path "$base/off"
if ($LASTEXITCODE) { throw 'Baseline build failed' }
dotnet build $project -c Release --artifacts-path "$base/on" "-p:CustomAfterMicrosoftCommonTargets=$targets"
if ($LASTEXITCODE) { throw 'Runtime Async build failed' }

$index = 0
foreach ($variant in 'off','on','on','off') {
    $index++
    $output = "$base/$index-$variant"
    & "$base/$variant/bin/AppShell.Avalonia.Benchmarks/release/AppShell.Avalonia.Benchmarks.exe" --output $output
    if ($LASTEXITCODE) { throw "Run $index failed" }
    Import-Csv "$output/summary.csv" | Where-Object mode -In 'Native','Shell' | Format-Table
}
```

## Эмулятор Android x64

Для API 34 и выше используйте отдельное тестовое устройство. Для обычной
сборки нужен первый APK, для экспериментальной второй.

```powershell
$project = 'tests/AppShell.Avalonia.Benchmarks'
$targets = (Resolve-Path "$project/RuntimeAsync.targets").Path
$base = Join-Path $PWD "artifacts/benchmarks/android-$(Get-Date -Format yyyyMMdd-HHmmss)"
dotnet build $project -c Release -r android-x64 -p:AppShellBenchmarkAndroid=true --artifacts-path "$base/off"
dotnet build $project -c Release -r android-x64 -p:AppShellBenchmarkAndroid=true --artifacts-path "$base/on" "-p:CustomAfterMicrosoftCommonTargets=$targets"
```

APK находится в `<вариант>/bin/AppShell.Avalonia.Benchmarks/release_android-x64/dev.appshell.benchmarks-Signed.apk`.
Установите его на эмулятор через `adb install -t` и запустите AppShell Benchmarks.
В режиме короткой проверки добавьте при сборке `-p:BenchmarkSmoke=true`.
После сообщения об успешном завершении скопируйте данные и удалите тестовый APK
перед переходом к следующему варианту. Если устройств несколько, укажите
`adb -s <serial>` для каждой команды.

```powershell
$files = '/sdcard/Android/data/dev.appshell.benchmarks/files'
$run = (adb shell cat "$files/current.txt").Trim()
adb pull "$files/$run" "$base/$run"
```

## Чтение результатов

- `Native` использует TabControl, TabItem и NavigationPage. `ShellFluent` применяет
  к AppShell тему TabControl. `Shell` использует тему библиотеки. Анимации выключены.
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
