# Материалы для магазинов

| Файл | Что внутри |
|---|---|
| [listing.en.md](listing.en.md) | Основные тексты, английский |
| [listing.ru.md](listing.ru.md) | Второй язык, русский |
| [forms.md](forms.md) | Черновики ответов в анкетах |
| [privacy-policy.en.md](privacy-policy.en.md), [privacy-policy.ru.md](privacy-policy.ru.md) | Черновик политики конфиденциальности |

## Остальные поля

| Поле | Ответ |
|---|---|
| Категория Google Play | Игры → Головоломки |
| Категория App Store | Игры → Головоломка, вторая: Казуальные |
| Цена | бесплатно, с рекламой, без покупок |
| Основной язык | английский (US), второй русский |
| Почта поддержки | указывает владелец, её видят игроки |
| Адрес сайта поддержки | App Store требует страницу поддержки: подойдёт простая страница с почтой |
| Copyright (App Store) | год и имя владельца |

## Картинки

Папка `en` для основной английской страницы, `ru` для русской. Устройство одинаковое.

| Куда загружать | Файлы | Размер |
|---|---|---|
| Google Play, App icon | `icons/1-tisha/google-play-512.png` | 512 × 512 |
| Google Play, Feature graphic | `en/google-play/feature-graphic.jpg` | 1024 × 500 |
| Google Play, Phone screenshots | `en/google-play/phone` | 1440 × 2560, 8 штук |
| Google Play, 7-inch tablet | `en/google-play/tablet-7` | 1080 × 1920, 8 штук |
| Google Play, 10-inch tablet | `en/google-play/tablet-10` | 1440 × 2560, 8 штук |
| App Store, iPhone 6,3 дюйма (нужен хотя бы один снимок) | `en/app-store/iphone-6.3` | 1206 × 2622, 8 штук |
| App Store, iPhone 6,9 дюйма | `en/app-store/iphone-6.9` | 1320 × 2868, 8 штук |

Иконку App Store берёт из самой сборки. Снимков для iPad нет: игра выпускается только для iPhone.

Кадры отрисованы кодом игры вне редактора Unity, на картинке 2 особые фишки расставлены вручную. Перед выпуском сравните их с телефоном.

## Как поменять иконку

Сейчас стоит вариант 1, ёжик Тиша. Окончательно иконку выбирает владелец. В `icons` лежат ещё клубника (`2-strawberry`) и радужный шар (`3-rainbow-ball`). Чтобы поставить другой вариант, скопируйте три файла и соберите игру заново:

```
cp store/icons/2-strawberry/icon.png store/icons/2-strawberry/icon_background.png store/icons/2-strawberry/icon_foreground.png Assets/Icons/
```

В Google Play загрузите `google-play-512.png` из той же папки.

**Возраст.** Google проверяет, не рассчитана ли страница игры на детей. Мультяшный ёжик на иконке и обложке повышает вероятность таких вопросов при возрасте 13+. Если Google их задаст, самое простое: поставить вариант 2 или 3.
