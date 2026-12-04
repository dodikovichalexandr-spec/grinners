# Заливка GRINNERS на GitHub через GitHub Desktop

Репозиторий уже создан: https://github.com/dodikovichalexandr-spec/grinners (Public, пустой).
Локальный git-репозиторий уже готов: 261 файл, коммит `GRINNERS: Unity project + Android CI (GameCI)`, remote `origin` прописан.

## Шаги (2 минуты)

1. Открой **GitHub Desktop** (он у тебя установлен).
2. Если не залогинен: **File → Options → Accounts → Sign in to GitHub.com**.
3. **File → Add local repository…**
4. Путь: `C:\Users\user\Downloads\Grinners_GitHub_stage`
5. Если GitHub Desktop спросит «this directory does not appear to be a Git repository» — нажми **create a repository** НЕ надо, вместо этого проверь путь (должна быть папка с `.git`).
6. Слева появится репозиторий. Сверху кнопка **Push origin** (или **Publish branch**) → нажми.
7. Дождись «Pushed to origin».

## Проверка

Открой https://github.com/dodikovichalexandr-spec/grinners — должны быть папки:
`Assets`, `Packages`, `ProjectSettings`, `.github`, файлы `README.md`, `.gitignore`.

Внутри `.github/workflows/` — `build-android.yml`.

## Дальше

1. Settings → Secrets and variables → Actions → New repository secret:
   Name: `UNITY_LICENSE`, Secret: весь текст `C:\ProgramData\Unity\Unity_lic.ulf`.
2. Actions → Build Android APK → Run workflow (main).
3. Через 15–25 мин: Artifacts → Grinners-APK → внутри Grinners.apk.

## Если GitHub Desktop не хочет пушить

В нём: **Repository → Repository settings… → Remote** — проверь, что URL:
`https://github.com/dodikovichalexandr-spec/grinners.git`
Затем снова **Push origin**.
