<a id="english"></a>
# How Eternal Space Saver works

[Back to the guide](../README.md) · [Русский ↓](#russian)

## Where the space comes from

Textures often ship with several ready-made resolutions called mip levels. For example, a texture with 4096, 2048, 1024 and 512 px levels could lose its largest level at 2048 or its two largest levels at 1024. The [build profile](../app/profile.txt) specifies exactly which blocks are eligible. The tool copies surviving data without re-encoding it.

Display resolution is independent of texture resolution. Close-up weapons and illustrations can lose detail even at 1080p. Unchanged `.resources` headers may still reference removed levels. Streaming glitches or crashes are possible.

## From selection to replacement

1. **Identify the installation.** [Engine.cs](../app/Engine.cs) checks the executable, folder name, Steam App ID and Build ID. Before writing, it checks Steam’s installation state and looks for running game and launcher processes.
2. **Estimate the savings.** The app adds up file sizes under the game directory, skipping reparse points. File sizes and local records indicate the likely archive state. The 2048 option targets the highest group of blocks. The 1024 option targets both groups. Deselecting the preset skips texture archives. Estimates do not establish integrity.
3. **Plan the output.** [Archive.cs](../app/Archive.cs) validates entry bounds, unique IDs and preload references. It rebuilds the index with 16-byte alignment and preserves shared offsets where specified by the profile. Savings include archive size differences and optionally the intro. Temporary space is the largest planned output plus 64 MiB.
4. **Verify inputs.** Verify reads SHA-256 hashes of the selected profile’s archives and the intro if present. It downloads nothing and leaves the game untouched. Optimization also checks each archive before modifying it. A mismatch stops processing.
5. **Write and check.** The app creates a temporary file beside the original, writes the index and copies retained blocks. At 1024 it checks the output against a reference SHA-256. At 2048 it compares retained data byte for byte, then stores the size and SHA-256 in `%LOCALAPPDATA%\EternalSpaceSaver`. Keep this record for future recognition of 2048 files.
6. **Replace one file at a time.** After checking conditions again, the app calls `File.Replace`. If selected, it checks and removes only `Boot_Sequence.bk2` at the end. Normal cancellation removes the current temporary file. Completed replacements remain in place. To go from 1024 back to 2048, restore originals via Steam first.

## Release checks

- Run [synthetic tests](../tests/Tests.cs) and check the profile totals of 25 archives and 13,891 IDs. On one local sample, compare both direct 1024 and 2048 → 1024 against the same reference.
- Audit the installed game in read-only mode. Render [both languages](../tests/LayoutTest.cs) using sample figures. The UI uses GB and ГБ for 2³⁰ bytes, Mb and МиБ for 2²⁰ bytes. Values are rounded independently.
- Build from a clean source copy and check the archived executable. Early gameplay tests included combat and showed visible detail loss in some illustrations. File checks cannot establish full campaign or DLC compatibility. Neither a full campaign run nor full DLC runs have been verified on this version.

<a id="russian"></a>
# Как работает Eternal Space Saver

[English ↑](#english) · [К инструкции](../README.ru.md)

## Почему игра занимает меньше места

У одной текстуры есть несколько готовых копий разного размера. Движок выбирает подходящую в зависимости от расстояния и других условий. Эти копии называют mip-уровнями. Например, если доступны 4096, 2048, 1024 и 512 px, при лимите 2048 можно исключить самый крупный уровень, а при 1024 — два верхних. Это упрощённый пример. Какие именно блоки убрать, определяет [профиль сборки](../app/profile.txt).

Сохранившиеся данные копируются без повторного кодирования. Разрешение монитора не задаёт нужный размер текстуры. Даже в Full HD на оружии вблизи и иллюстрациях могут исчезнуть мелкие детали. Заголовки в файлах `.resources` остаются прежними и могут ссылаться на отсутствующие уровни. Возможны проблемы с подгрузкой и вылеты.

## От выбора режима до замены файла

1. **Распознавание.** [Engine.cs](../app/Engine.cs) сверяет имя папки, EXE, App ID и Build ID по манифесту Steam. Перед записью проверяет состояние Steam и отсутствие процессов игры и лаунчера.
2. **Расчёт.** Программа суммирует размеры файлов в папке игры, пропуская точки повторной обработки. По размеру архива и локальным записям определяет вероятное состояние. Для лимита 1024 использует обе группы блоков профиля, для 2048 — только самую крупную. Если снять выбор, архивы текстур пропускаются. Расчёт не подтверждает целостность.
3. **План.** [Archive.cs](../app/Archive.cs) проверяет границы записей, уникальность идентификаторов и ссылки предзагрузки. Строит новую таблицу, выравнивает начала блоков по 16 байтам и учитывает общие смещения в архивах с соответствующим признаком. Экономия равна сумме разниц размеров и, по выбору, размера заставки. Для работы нужен самый большой выходной архив плюс запас 64 МиБ.
4. **Проверка.** «Проверить» читает SHA-256 архивов выбранного профиля и присутствующей заставки, ничего не скачивает и не записывает в игру. При оптимизации программа также проверяет вход каждого изменяемого архива. Если есть расхождение, обработка останавливается.
5. **Запись.** Рядом с оригиналом создаётся временный файл. Программа записывает таблицу и переносит оставшиеся блоки. Для 1024 сверяет результат с эталонным SHA-256. Для 2048 повторно проходит по сохраняемым данным, сравнивает их побайтно и записывает размер и SHA-256 в `%LOCALAPPDATA%\EternalSpaceSaver`. Эта запись нужна для последующего распознавания 2048.
6. **Замена.** После повторной проверки условий программа заменяет один архив через `File.Replace`. По запросу в конце проверяет и удаляет только `Boot_Sequence.bk2`. При штатной отмене удаляет текущий временный файл. Уже заменённые архивы остаются. Для возврата на 2048 с 1024 сначала восстанови оригиналы через Steam.

## Как проверяем выпуск

- Сверяем [синтетические тесты](../tests/Tests.cs) и состав профиля — 25 архивов, 13 891 идентификатор. На локальном образце одного архива сравниваем прямой переход на 1024 и путь через 2048 с одним и тем же эталоном.
- Проверяем установленную игру в режиме чтения. Отдельно отрисовываем [окно](../tests/LayoutTest.cs) на двух языках с демонстрационными значениями. В интерфейсе ГБ и GB означают 2³⁰ байт, МиБ и Mb — 2²⁰ байт. Каждое число округляется отдельно.
- Проверяем сборку из чистой копии исходников и сверяем EXE из ZIP. Проверки файлов не гарантируют прохождение игры. В ранних игровых тестах бои работали, на некоторых иллюстрациях была видна потеря деталей. Полное прохождение кампании и обоих DLC на этой версии не проверено.
