<div class="header" align="center">
<img alt="Space Station 14" width="880" height="300" src="https://raw.githubusercontent.com/space-wizards/asset-dump/de329a7898bb716b9d5ba9a0cd07f38e61f1ed05/github-logo.svg">
</div>

Maid — форк [Space Station 14](https://github.com/space-wizards/space-station-14), ремейка SS13 на движке [Robust Toolbox](https://github.com/space-wizards/RobustToolbox).

Чтобы не форкать сам движок, клиент и сервер загружают «контентный пакет» — всё, что нужно для игры на конкретном сервере. Этот репозиторий — контентный пакет Maid: оригинальный контент SS14 и поверх него модули Maid.

## Ссылки

<div class="header" align="center">

[Discord Maid](https://discord.gg/maidstation14) | [Вики](https://maidstation14.ru/) | [Space Station 14](https://github.com/space-wizards/space-station-14)

</div>

## Контрибьютинг

Мы рады любому вкладу в проект. Перед открытием PR ознакомьтесь с [нашими правилами](./CONTRIBUTING.md). Если нужна помощь — пишите в Discord.

## Сгенерированный ИИ контент

Проект не принимает низкокачественный или целиком сгенерированный ИИ контент. Например:

- Любой код (включая YAML), сгенерированный инструментами вроде GitHub Copilot, ChatGPT и подобных.
- Генеративные ИИ изображения, звуки и другие ресурсы.
- Автоматически сгенерированные доки, issue и описания PR.

## Сборка

1. Клонируйте репозиторий:
```shell
git clone https://github.com/TheMaidDev/NewMaid-14.git
```
2. Перейдите в папку проекта и запустите `RUN_THIS.py`, чтобы инициализировать подмодули и загрузить движок:
```shell
cd NewMaid-14
python RUN_THIS.py
```
3. Соберите и запустите:
   - Rider: конфигурации запуска `Maid Server+Client`, `Maid Client`, `Maid Server`.
   - VS Code: `Maid Server/Client`, `Maid Client`, `Maid Server`.
   - Скрипты: `runserver` и `runclient` (`.sh` / `.bat`).
   - Или вручную: `dotnet build`, затем запуск `Content.Server` и `Content.Client`.

Модули Maid ничем не связаны с оригинальными проектами SS14, поэтому сборка одного только `Content.Client` или `Content.Server` оставит их устаревшими. Конфигурации запуска и скрипты сами собирают нужные модули.

[Подробная инструкция по настройке окружения (от визденов).](https://docs.spacestation14.com/en/general-development/setup.html)

## Лицензия

- Код Space Station 14 распространяется по [лицензии MIT](./LICENSE.TXT) (© Space Wizards Federation).
- Код Maid в папке `Maid/` распространяется по [лицензии MIT](./Maid/LICENSE.TXT) (© разработчики Maid).

Большинство ресурсов распространяется по лицензии [CC-BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), если не указано иначе. Лицензия и авторы каждого ресурса указаны в его файле метаданных (`meta.json` или `attributions.yml`).
