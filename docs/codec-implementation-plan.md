# План: встроенные реализации кодеков TIFF

## Состояние реализации

- Фазы 0–4 реализованы: каркас, PackBits, Deflate (zlib), LZW, integer predictor.
- CCITT RLE/RLEW, Group 3 и Group 4 реализованы отдельным пакетом
  `Saraff.Tiff.Compression.Ccitt` (encode + decode, 1D/2D, EOL, `FillOrder`,
  multi-strip через `TiffCodecBlockInfo`), с golden- и GDI+ interop-тестами.
- Проверено round-trip и fuzz-smoke; LZW проверен interop-тестами с GDI+.
- Hardening: mutation-fuzz, standalone fuzz harness, BenchmarkDotNet baseline
  и nightly workflow реализованы; осталось длительное 24h-fuzz и сравнение с
  LibTIFF/ImageMagick.
- Осталось: floating-point predictor (фаза 5).

## Цель

Добавить в `Saraff.Tiff.NET` готовые реализации кодеков сжатия, которые
подключаются через уже существующие точки расширения (`ITiffCompressionCodec`,
`TiffCodecRegistry`). Библиотека остаётся без внешних зависимостей и сохраняет
поддержку `netstandard2.0`, `net48`, `net10.0`.

## Текущее состояние

- `TiffCodecRegistry` содержит встроенные `NONE`, PackBits, LZW и Deflate.
- `TiffReader.ReadData(handle, count, compression, context)` и
  `TiffWriter.WriteData(data, compression, context)` используют реестр.
- `TiffCodecContext` передаёт байтовый порядок, значения тегов и
  `TiffCodecBlockInfo`.
- CCITT G4-декодер реализован отдельным пакетом
  `Saraff.Tiff.Compression.Ccitt`.
- Тесты кодеков лежат в `tests/Saraff.Tiff.Tests/BuiltInCodecTests.cs` и
  `tests/Saraff.Tiff.Compression.Ccitt.Tests/`.

## Границы работ

### Входит в план

1. `PackBits` — `TiffCompression.PACKBITS` (32773).
2. `Deflate` — `TiffCompression.ADOBE_DEFLATE` (8) и `TiffCompression.DEFLATE` (32946).
3. `LZW` — `TiffCompression.LZW` (5).
4. Предикторы TIFF:
   - `Predictor = 2` (горизонтальное дифференцирование);
   - `Predictor = 3` (floating-point predictor) — отдельной фазой.
5. CCITT:
   - `CCITTRLE` (2) и `CCITTRLEW` (32771);
   - `CCITTFAX3`/`CCITT_T4` (3);
   - `CCITTFAX4`/`CCITT_T6` (4);
   - `FillOrder` (MSB2LSB/LSB2MSB), `T4Options`, `T6Options`.
6. Тесты, golden-файлы, fuzz-тесты, бенчмарки, документация.

### Не входит в план

- `JPEG`/`OJPEG` — требует внешней JPEG-библиотеки; остаётся подключаемым
  кодеком через `ITiffCompressionCodec`.
- `JP2000`, `JBIG`, `SGILOG`, `SGILOG24`, `PIXARFILM`, `PIXARLOG`, `DCS`,
  `IT8*`, `NEXT`, `THUNDERSCAN` — ниша/проприетарные схемы; остаются плагинами.
- BigTIFF и value-кодеки для `LONG8`/`SLONG8`/`IFD8` — отдельная задача,
  так как сам формат BigTIFF пока не поддерживается.
- Потоковый API кодеков: текущий контракт `byte[] -> byte[]` сохраняется.

## Архитектурные решения

### Размещение

```
src/Saraff.Tiff/Compression/                  (встроенные кодеки ядра)
    PackBitsCodec.cs
    DeflateCodec.cs
    LzwCodec.cs
    TiffPredictor.cs          (internal helper)
    ZlibContainer.cs          (internal, RFC 1950 поверх DeflateStream)
    TiffBuiltInCodecs.cs      (internal, регистрация встроенных кодеков)

src/Saraff.Tiff.Compression.Ccitt/            (отдельный пакет)
    CcittGroup4Codec.cs
    CcittCodecs.cs
    CcittBitReader.cs
    CcittTables.cs
    CcittGroup4Decoder.cs
```

Публичные классы CCITT находятся в пространстве имён
`Saraff.Tiff.Compression.Ccitt`. `TiffCodecRegistry` и `TiffCodecBlockInfo`
остаются в `Saraff.Tiff.Core`. Пакет не регистрируется автоматически:
подключение выполняется явно через `CcittCodecs.Register(TiffCodecRegistry)`
или `CcittCodecs.CreateRegistry()`. Это сохраняет ядро компактным и не
добавляет высокорисковый декодер в процесс тем, кто не читает fax-файлы.

### Информация о блоке

`TiffCodecBlockInfo` (пространство имён `Saraff.Tiff.Core`) описывает текущий
блок данных, который обрабатывает кодек:

- `RowsInStrip` — число строк в текущем strip (`0` означает «неизвестно»);
- `StripIndex` — нулевой индекс текущего strip;
- `TiffCodecBlockInfo.Empty` — значение по умолчанию (`0`/`0`).

Свойство `TiffCodecContext.BlockInfo` необязательно: существующие конструкторы
`TiffCodecContext` заполняют его значением `Empty`, поэтому изменение обратно
совместимо. Кодеки, для которых блок является strip (например, CCITT RLE/G3/G4),
должны использовать `BlockInfo` так:

- `RowsInStrip > 0` — использовать это значение для текущего strip (для
  последней полосы оно может быть меньше `RowsPerStrip`);
- `RowsInStrip == 0` — если в файле один strip, взять `ImageLength`; если
  полос несколько, бросить `ArgumentException` с требованием передать
  `TiffCodecBlockInfo`, а не угадывать длину;
- `StripIndex` — нулевой индекс полосы; проверять, что
  `StripIndex * RowsPerStrip + RowsInStrip <= ImageLength`.

### Реестр по умолчанию

- `new TiffCodecRegistry()` регистрирует встроенные кодеки ядра: `NONE`,
  `PackBits`, `Deflate` (оба идентификатора), `LZW`.
- `CCITTFAX4`/`CCITT_T6` не входит в реестр по умолчанию. Пакет
  `Saraff.Tiff.Compression.Ccitt` регистрируется явно:
  `CcittCodecs.Register(registry)`; `CcittCodecs.CreateRegistry()` возвращает
  реестр со встроенными кодеками и G4.
- `TiffCodecRegistry.CreateEmpty()` создаёт реестр без кодов.
- `TiffCodecRegistry.Default` остаётся процессным экземпляром без CCITT.
- `RegisterOrReplace` позволяет заменить встроенную или подключённую реализацию.

### Предикторы

Предиктор — не отдельный кодек, а преобразование перед сжатием/после
распаковки. Общий helper `TiffPredictor`:

- читает из `TiffCodecContext`: `Predictor`, `ImageWidth`, `BitsPerSample`,
  `SamplesPerPixel`, `PlanarConfiguration`, `RowsPerStrip`/`ImageLength`;
- поддерживает planar contiguous и separate;
- поддерживает 8/16/32-битные целочисленные сэмплы (фаза 2), затем
  floating-point predictor (фаза 3);
- если `Predictor != 1` и обязательных тегов нет, бросает
  `ArgumentException` с перечнем отсутствующих тегов вместо тихой выдачи
  неверных данных;
- применяется к каждому strip/tile отдельно.

Порядок: `encode = compress(predict(data))`,
`decode = unpredict(decompress(data))`.

### Защита от декомпрессионных бомб

Добавить в `TiffCodecContext` ограничение `MaxDecodedBytes` (0 = без лимита)
и/или проверку результата в `TiffReader.ReadData`. Кодеки обязаны:

- проверять заголовки и длины до крупных аллокаций;
- прекращать декодирование при превышении лимита;
- бросать `TiffFormatException` на повреждённых данных.

`TiffReader` при создании контекста по умолчанию задаёт лимит из нового
`TiffReaderOptions.MaxDecodedBytes` (предлагаемое значение по умолчанию —
256 MiB).

### Обработка ошибок

- Повреждённые/усечённые данные: `TiffFormatException`.
- Неподдерживаемая комбинация (например, CCITT для не-bilevel): `ArgumentException`
  или `TiffFormatException` с понятным сообщением.
- Неподдерживаемая компрессия: существующий `NotSupportedException` из реестра.

## Фазы

### Фаза 0. Каркас и тестовая инфраструктура

Задачи:

1. Добавить `TiffBuiltInCodecs` и регистрацию в `TiffCodecRegistry`.
2. Добавить `TiffCodecRegistry.CreateEmpty()`.
3. Подготовить каталог тестовых данных `tests/Saraff.Tiff.Tests/Assets/Compression/`.
4. Добавить helper для чтения/записи TIFF с кодеком и построения
   `TiffCodecContext` из набора тегов.
5. Обновить существующий тест `CompressionCodec_UnregisteredCompressionThrows`:
   `LZW` станет встроенным, поэтому использовать действительно неподдерживаемый
   идентификатор (например, `TiffCompression.JPEG`).

Критерий готовности: сборка и старые тесты проходят; новый тест подтверждает,
что дефолтный реестр содержит встроенные кодеки.

### Фаза 1. PackBits

Задачи:

1. Реализовать `PackBitsCodec` по спецификации TIFF 6.0:
   - `0..127` — literal run длиной `n + 1`;
   - `129..255` — repeat run длиной `257 - n`;
   - `128` — no-op.
2. Проверки границ на decode; корректный encode для всех длин, включая
   одиночные байты и длинные серии.
3. Тесты: примеры из спецификации, round-trip случайных данных, усечённые и
   некорректные потоки.

Критерий готовности: golden-векторы и round-trip проходят; fuzz не вызывает
исключений, кроме `TiffFormatException`.

### Фаза 2. Deflate (zlib)

Задачи:

1. Реализовать `ZlibContainer`:
   - запись zlib-заголовка (`CMF/FLG`, `0x78 0x9C`), payload через
     `DeflateStream`, trailer Adler-32;
   - проверка заголовка, метода сжатия, FCHECK и Adler-32 при чтении.
2. `DeflateCodec` параметризуется `TiffCompression`:
   - `new DeflateCodec(TiffCompression.ADOBE_DEFLATE)`;
   - `new DeflateCodec(TiffCompression.DEFLATE)`.
3. На `net10.0` использовать `ZLibStream` при наличии; на
   `netstandard2.0`/`net48` — `DeflateStream` + `ZlibContainer`.
4. Опционально: принимать «сырой» Deflate без zlib-обёртки для совместимости
   с ошибочными файлами (отдельным флагом/эвристикой, по умолчанию выключено).
5. Тесты: RFC 1950/1951 векторы, round-trip, оба идентификатора компрессии,
   повреждённый Adler-32.

Критерий готовности: файлы читаются `System.IO.Compression` и наоборот;
golden-файлы, созданные независимым инструментом, декодируются корректно.

### Фаза 3. LZW

Задачи:

1. Реализовать TIFF-вариант LZW:
   - MSB-first упаковка кодов;
   - `ClearCode = 256`, `EOI = 257`, первые свободные коды с 258;
   - ширина 9..12 бит, корректное увеличение ширины и сброс таблицы.
2. Энкодер и декодер с ограничением таблицы 4096 кодов.
3. Защита от зацикливания и выхода за границы на повреждённых потоках.
4. Тесты:
   - известные LZW-векторы TIFF;
   - golden-файлы, созданные LibTIFF/ImageMagick;
   - round-trip на случайных данных;
   - потоки с ранним `EOI`, отсутствующим `ClearCode`, переполнением таблицы.

Критерий готовности: совместимость с эталонными файлами; round-trip; fuzz.

### Фаза 4. Предикторы (integer)

Задачи:

1. Реализовать `TiffPredictor` для `Predictor = 2`:
   - 8/16/32-битные сэмплы;
   - contiguous и separate;
   - корректная работа с byte order;
   - все строки, включая неполный последний strip.
2. Интегрировать в `LzwCodec` и `DeflateCodec` (и `PackBitsCodec` — по
   возможности, если предиктор указан).
3. Валидация контекста и понятные ошибки при отсутствии тегов.
4. Тесты: RGB 8-bit, grayscale 16-bit, planar separate, несколько strip,
   big-endian/little-endian.

Критерий готовности: эталонные изображения с `Predictor = 2` декодируются
побайтово корректно; round-trip.

### Фаза 5. Floating-point predictor (Predictor = 3)

Задачи:

1. Реализовать байтовый shuffle/unshuffle для float/double.
2. Поддержать `TIFF_FLOAT`/`TIFF_DOUBLE` и `SampleFormat = IEEEFP`.
3. Тесты на известных значениях и граничных случаях.

Критерий готовности: golden-файлы с `Predictor = 3` читаются корректно.

### Фаза 6. CCITT RLE, Group 3 и Group 4

Статус: реализовано в отдельном пакете `Saraff.Tiff.Compression.Ccitt`.
Поддержаны `CCITTRLE`/`CCITTRLEW`, `CCITTFAX3` (T.4, 1D/2D) и `CCITTFAX4`
(T.6), кодирование и декодирование.

Задачи:

1. [выполнено] Битовый ввод/вывод с учётом `FillOrder`, общий для всех CCITT.
2. [выполнено] Таблицы modified Huffman T.4: terminating, makeup и общие
   extended makeup; повтор makeup для run > 2560.
3. [выполнено] RLE/RLEW: 1D, byte alignment для Compression 2 и word
   alignment для RLEW.
4. [выполнено] Group 3: EOL, fill bits при чтении и записи по
   `T4Options.FILLBITS`, 1D/2D, чередование 1D/2D (`K = 2`), без RTC.
5. [выполнено] Group 4: Pass, Horizontal, Vertical ±1..3, EOFB; encoder +
   decoder.
6. [выполнено] Интеграция с `TiffCodecBlockInfo`:
   - `RowsInStrip`/`StripIndex`; fallback на `ImageLength` только для одного strip;
   - `ArgumentException` для многополосного вызова без BlockInfo;
   - проверка `RowsInStrip <= RowsPerStrip` и попадания strip в `ImageLength`.
7. [выполнено] Валидация `BitsPerSample == 1`, `SamplesPerPixel == 1`,
   `ImageWidth > 0`, `FillOrder` 1/2, `PhotometricInterpretation` 0/1.
8. [выполнено] Тесты:
   - golden G4 от GDI+ со сверкой побайтово;
   - G4/G3 1D/2D encode/decode interop с GDI+ в обе стороны;
   - `FillOrder` 1/2, `BlackIsZero` без инверсии сырых сэмплов, несколько strip
     через `TiffWriter`;
   - RLE/RLEW round-trip, byte/word alignment и независимые fixtures;
   - ошибки: multi-strip без BlockInfo, неверный BlockInfo, не-bilevel,
     неподдерживаемый photometric, усечение, `MaxDecodedBytes`;
   - ширины 1, 7, 8, 9, 17, 64, 100, 1728; fuzz-smoke на случайных данных.
9. [ограничение] Uncompressed/extension mode (`T6Options`/`T4Options`) не
   поддерживается.
10. [hardening] Полноценный fuzz и бенчмарки — см. фазу 8.

Критерий готовности: все четыре схемы проходят round-trip, G3/G4 совместимы с
GDI+ в обе стороны; G4-мультиполосные файлы читаются через
`TiffCodecBlockInfo`; fuzz-smoke не приводит к неожиданным исключениям и
зависаниям.

### Фаза 7. Документация и интеграция

Задачи:

1. [выполнено] Обновить `README.md`: список кодеков, требования к контексту,
   ограничения, ссылка на пакет.
2. [выполнено] Обновить `CHANGELOG.md`, `docs/publishing.md` и README пакета.
3. [выполнено] Добавить interop-тесты GDI+ (Windows/net48) для G3/G4 в обе
   стороны.
4. [выполнено] Проверить `dotnet build`/`dotnet test` на всех TFMs, CI и
   `verify-version.ps1` для двух пакетов.
5. [перенесено] Бенчмарки — в фазу 8 (hardening).

Критерий готовности: документация соответствует фактическому набору; CI
зелёный.

### Фаза 8. Hardening: fuzz и бенчмарки

Статус: fuzz-инструмент, mutation-smoke в xUnit, BenchmarkDotNet-проект,
nightly workflow и baseline в `docs/benchmarks.md` реализованы. Осталось:
длительный 24-часовой прогон и сравнение с LibTIFF/ImageMagick.

Цель: доказать устойчивость декодеров к недоверенному вводу и зафиксировать
производительность и размер до релиза.

#### 8.1. Fuzz

1. Цели: `CcittRleCodec` (оба варианта), `CcittGroup3Codec` (`T4Options` 0/1),
   `CcittGroup4Codec`; отдельно путь `TiffReader` + multi-strip.
2. Корпус: валидные seed-потоки (golden G3/G4/RLE) и мутации:
   - усечение в каждой позиции;
   - вставка, удаление и инверсия битов/байтов;
   - случайные данные;
   - экстремальные `ImageWidth`/`RowsInStrip`/`FillOrder`/photometric;
   - повреждённые EOL, теги, опорные строки.
3. Инварианты:
   - на некорректный поток — только `TiffFormatException` или
     `NotSupportedException`; на некорректный контекст — `ArgumentException`;
   - нет `IndexOutOfRangeException`, `OverflowException`,
     `OutOfMemoryException`, зависаний;
   - ограничение времени на вход и памяти (`MaxDecodedBytes`);
   - отсутствие чтения за границами буфера.
4. Инструменты:
   - property-based тесты (FsCheck) или собственный мутатор в xUnit;
   - harness для SharpFuzz/libFuzzer/AFL++ в nightly;
   - corpus в `tests/Saraff.Tiff.Compression.Ccitt.Tests/Fuzz/Corpus`,
     фиксированный seed.
5. CI:
   - PR: fuzz-smoke 30–60 с на net10.0 (Linux) и net48 (Windows);
   - nightly: 15–30 мин, найденные входы сохраняются как regression-тесты.
6. Критерий: 24 часа суммарного fuzz без падений/OOM/зависаний; найденные
   дефекты закрыты и добавлены в корпус.

#### 8.2. Бенчмарки

1. BenchmarkDotNet в `benchmarks/Saraff.Tiff.Benchmarks` или отдельный
   `Saraff.Tiff.Compression.Ccitt.Benchmarks`:
   - decode/encode G4, G3 (1D/2D), RLE/RLEW;
   - 1 MP и 8 MP bilevel, профили «текст», «шум», «пустые строки»;
   - ширины 1728, 2480, 2550; multi-strip.
2. Метрики: throughput (MP/s), allocations/op, compressed size, GC.
3. Сравнение: GDI+ (Windows) и LibTIFF/ImageMagick (если доступны) по размеру
   и скорости; baseline — в `docs/benchmarks.md`.
4. CI: не гейтить PR; nightly/manual job с публикацией артефактов.
5. Критерий: регрессии > 10% ловятся; размер не хуже эталона > 5%;
   задокументированы ограничения `byte[]`-API (нет streaming).

#### 8.3. Дополнительно

- Проверить лимиты: `width <= 1<<20`, decoded size <= `MaxDecodedBytes`,
  отсутствие переполнений при `stride * rows`.
- Проверить run > 2560, нулевые run, строки без изменений, полностью чёрные и
  белые strip.
- Зафиксировать поведение при нехватке памяти и обрыве потока.
- Добавить regression-тесты на каждый найденный fuzz-дефект.

## Тестовая стратегия

- **Unit**: примеры из спецификаций, граничные значения, ошибки.
- **Round-trip**: случайные данные разной длины и энтропии.
- **Golden files**: небольшие TIFF-файлы, созданные независимым инструментом
  (LibTIFF/ImageMagick), с ожидаемым исходным raster.
- **Fuzz**: corpus валидных seed + мутации (усечение, вставка/удаление,
  инверсия), фиксированный seed, лимиты времени/памяти; найденные входы
  становятся regression-тестами. Допустимы только `TiffFormatException`,
  `NotSupportedException` и `ArgumentException` (для контекста).
- **Security limits**: `MaxDecodedBytes`, `width <= 1<<20`, отсутствие
  переполнений при `stride * rows`.
- **Interop**: GDI+ на Windows (G3/G4 encode и decode), `System.IO.Compression`
  для Deflate.
- **Endianness**: little/big endian для каждого кодека.
- **Strip metadata**: RLE/G3/G4 с `TiffCodecBlockInfo` (несколько strip,
  короткая последняя полоса) и без него (одиночный strip).
- **Benchmarks**: BenchmarkDotNet для encode/decode, throughput, allocations,
  compressed size; baseline и сравнение с GDI+/LibTIFF.

## Риски

1. **LZW**: тонкости смены ширины кода и TIFF-совместимости; нужны эталонные
   файлы и тесты на реальных данных.
2. **CCITT**: RLE/RLEW, G3 и G4 реализованы и проверены golden/GDI+
   interop-тестами. Остаточный риск — устойчивость к повреждённому вводу и
   производительность; закрывается фазой 8 (fuzz/бенчмарки).
   `TiffCodecBlockInfo` снимает неоднозначность многополосных файлов: без
   `RowsInStrip` декодер требует BlockInfo для любого файла, кроме одиночного
   strip.
3. **Predictor**: ошибки в расчёте row stride и planar-режимах; покрыть
   тестами все комбинации.
4. **Deflate/zlib**: разные версии `DeflateStream`; zlib-обёртка должна быть
   единообразной на всех TFMs.
5. **Память**: текущий контракт `byte[] -> byte[]` не потоковый; большие
   изображения требуют лимитов и документирования.
6. **JPEG и проприетарные кодеки** остаются вне ядра, чтобы не тянуть
   зависимости и не раздувать пакет.

## Порядок поставки

1. PR 1: Фаза 0 + PackBits.
2. PR 2: Deflate + zlib.
3. PR 3: LZW + integer predictor.
4. PR 4: floating-point predictor.
5. PR 5a: CCITT G4 decoder в отдельном пакете, интеграция с
   `TiffCodecBlockInfo` — выполнено.
6. PR 5b: CCITT RLE/RLEW + Group 3 + G4 encoder, GDI+ interop — выполнено.
7. PR 6: hardening (фаза 8): fuzz, бенчмарки, regression-корпус.
8. PR 7: финальная документация и релиз 2.2.0.

Каждый PR должен содержать тесты и обновление `CHANGELOG.md`.
