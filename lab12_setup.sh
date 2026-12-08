#!/usr/bin/env bash
# Налаштування лабораторної 12: запускати з кореня проєкту (де лежить CrossApp.slnx).
set -e
cd "$(dirname "$0")"

# 1) Blazor Web App (Interactive Server) із шаблону .NET 10 — layout, стилі, bootstrap, App.razor.
if [ ! -f src/Web/Web.csproj ]; then
  dotnet new blazor -n Web -o src/Web -f net10.0 --interactivity Server --all-interactive
fi

# 2) Наші файли поверх шаблону: Program.cs, appsettings.json, порт 5090, Contracts, Services, сторінки.
if [ -d lab12_web ]; then
  cp -r lab12_web/. src/Web/
  rm -rf lab12_web
fi

# 3) Пункт меню «Товари» замість демо-сторінки Counter (якщо розмітка шаблону інша — просто пропускається).
NAV=src/Web/Components/Layout/NavMenu.razor
if [ -f "$NAV" ]; then
  sed -i 's|href="counter"|href="products"|; s| Counter$| Товари|' "$NAV"
fi

# 4) Перевірки правил лаби: Web не посилається на Infrastructure, у коді Web немає localhost.
grep -q "Infrastructure" src/Web/Web.csproj && echo "ПОМИЛКА: Web посилається на Infrastructure" || echo "Web без Infrastructure"
grep -rn "localhost" src/Web --include=*.razor --include=*.cs --exclude-dir=bin --exclude-dir=obj && echo "ПОМИЛКА: localhost у коді Web" || echo "У .razor/.cs Web немає localhost"

# 5) Збірка і тести (Web.csproj і Web.Tests уже записані в CrossApp.slnx).
dotnet build
dotnet test
echo
echo "Термінал 1:  dotnet run --project src/Api --urls http://localhost:5080"
echo "Термінал 2:  dotnet run --project src/Web --urls http://localhost:5090"
echo "Браузер:     http://localhost:5090/products"
