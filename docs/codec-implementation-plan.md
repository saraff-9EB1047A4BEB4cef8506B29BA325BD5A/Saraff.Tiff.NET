# План: встроенные реализации кодеков TIFF

## Состояние реализации

- Фазы 0–4 реализованы: каркас, PackBits, Deflate (zlib), LZW, integer predictor.
- Проверено round-trip и fuzz-подобными тестами; LZW проверен interop-тестами
  с GDI+ в обе стороны.
- Осталось: floating-point predictor (фаза 5), CCITT RLE/G3/G4 (фаза 6),
  бенчмарки и финальная документация (фаза 7).

## Цель

Добавить в `Saraff.Tiff.NET` готовые реализации кодеков сжатия, которые
подключаются через уже существующие точки расширения (`ITiffCompressionCodec`,
`TiffCodecRegistry`). Библиотека остаётся без внешних зависимостей и сохраняет
поддержку `netstandard2.0`, `net48`, `net10.0`.

## Текущее состояние

- `TiffCodecRegistry` уже умеет хранить кодеки; по умолчанию зарегистрирован
  только `TiffCompression.NONE`.
- `TiffReader.ReadData(handle, count, compression, context)` и
  `TiffWriter.WriteData(data, compression, context)` используют реестр.
- `TiffCodecContext` передаёт байтовый порядок и значения тегов.
- Реализаций сжатия нет; `README.md` и `CHANGELOG.md` это фиксируют.
- Тесты расширяемости лежат в `tests/Saraff.Tiff.Tests/CodecTests.cs`.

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
src/Saraff.Tiff/Compression/
    PackBitsCodec.cs
    DeflateCodec.cs
    LzwCodec.cs
    TiffPredictor.cs          (internal helper)
    ZlibContainer.cs          (internal, RFC 1950 поверх DeflateStream)
    TiffBuiltInCodecs.cs      (internal, регистрация встроенных кодеков)
    Ccitt/
        CcittBitReader.cs
        CcittBitWriter.cs
        CcittTables.cs
        CcittRleCodec.cs
        CcittGroup3Codec.cs
        CcittGroup4Codec.cs
```

Публичные классы кодеков находятся в пространстве имён
`Saraff.Tiff.Compression`. `TiffCodecRegistry` остаётся в
`Saraff.Tiff.Core`; встроенные кодеки регистрируются через внутренний
`TiffBuiltInCodecs.Register(TiffCodecRegistry)`.

### Реестр по умолчанию

- `new TiffCodecRegistry()` регистрирует все встроенные кодеки: `NONE`,
  `PackBits`, `Deflate` (оба идентификатора), `LZW`, `CCITT*`.
- Добавить `TiffCodecRegistry.CreateEmpty()` для тестов и сценариев, где нужен
  только явно зарегистрированный набор.
- `TiffCodecRegistry.Default` остаётся процессным экземпляром с полным набором.
- `RegisterOrReplace` позволяет заменить встроенную реализацию.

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

### Фаза 6. CCITT

Задачи:

1. Битовый ввод/вывод с учётом `FillOrder` и выравнивания.
2. Таблицы modified Huffman (white/black run lengths) по T.4.
3. `CcittRleCodec`:
   - `CCITTRLE` (2);
   - `CCITTRLEW` (32771) с word alignment.
4. `CcittGroup3Codec`:
   - 1D и 2D режимы по `T4Options`;
   - EOL, fill bits, опция uncompressed.
5. `CcittGroup4Codec`:
   - чистый 2D (T.6), `T6Options`.
6. Валидация: `BitsPerSample == 1`, корректные `ImageWidth`/`ImageLength`.
7. Тесты:
   - эталонные fax-изображения (G3/G4) от LibTIFF;
   - 1D/2D, разные ширины и `FillOrder`;
   - усечённые/повреждённые потоки;
   - round-trip (если реализован encoder; для G3/G4 encoder — отдельная
     подзадача, можно начать только с decoder).

Критерий готовности: декодирование эталонных G3/G4 файлов совпадает с
эталоном; fuzz не приводит к зависанию.

### Фаза 7. Документация, бенчмарки, интеграция

Задачи:

1. Обновить `README.md`: список встроенных кодеков, требования к контексту
   (Predictor, ImageWidth, BitsPerSample), ограничения.
2. Обновить `CHANGELOG.md`.
3. Добавить бенчмарки в `benchmarks/Saraff.Tiff.Benchmarks`:
   - encode/decode на 1 MP и 8 MP;
   - сравнение Compress/Decompress для PackBits/LZW/Deflate.
4. Добавить interop-тест с GDI+ (Windows/net48), где применимо.
5. Проверить `dotnet build`/`dotnet test` на всех TFMs и в CI.

Критерий готовности: документация соответствует фактическому набору; CI
зелёный; бенчмарки воспроизводимы.

## Тестовая стратегия

- **Unit**: примеры из спецификаций, граничные значения, ошибки.
- **Round-trip**: случайные данные разной длины и энтропии.
- **Golden files**: небольшие TIFF-файлы, созданные независимым инструментом
  (LibTIFF/ImageMagick), с ожидаемым исходным raster.
- **Fuzz**: случайные/усечённые/мутированные потоки; только
  `TiffFormatException`, без зависаний и OOM.
- **Security limits**: проверка `MaxDecodedBytes` и переполнений.
- **Interop**: GDI+ на Windows, `System.IO.Compression` для Deflate.
- **Endianness**: little/big endian для каждого кодека.

## Риски

1. **LZW**: тонкости смены ширины кода и TIFF-совместимости; нужны эталонные
   файлы и тесты на реальных данных.
2. **CCITT**: самый трудоёмкий и рискованный кодек; таблицы и 2D-кодирование
   требуют аккуратной проверки. Рекомендуется отдельный PR/этап.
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
5. PR 5: CCITT RLE + G3 + G4.
6. PR 6: документация, бенчмарки, финальная проверка.

Каждый PR должен содержать тесты и обновление `CHANGELOG.md`.
