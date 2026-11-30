#!/usr/bin/env bash
# Налаштування лабораторної 11: запускати з кореня проєкту (де лежить CrossApp.slnx).
set -e
cd "$(dirname "$0")"

# 1) Інструмент міграцій dotnet-ef 10.x (глобально, один раз на машину).
dotnet tool update --global dotnet-ef --version "10.*" || dotnet tool install --global dotnet-ef --version "10.*"
export PATH="$PATH:$HOME/.dotnet/tools"
dotnet ef --version

# 2) Infrastructure у solution (csproj уже містить EF Core Sqlite і Design та посилання на Core).
dotnet sln list | grep -q "Infrastructure.csproj" || dotnet sln add src/Infrastructure/Infrastructure.csproj
dotnet build

# 3) Міграція InitialCreate (лише якщо її ще немає) і застосування до data/app.db.
if [ ! -d src/Infrastructure/Migrations ]; then
  dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
fi
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api

# 4) Де лежить БД і які в ній таблиці (sqlite3 необов'язковий: sudo apt install sqlite3).
find . -name "app.db" -not -path "*/bin/*" -not -path "*/obj/*"
if command -v sqlite3 > /dev/null; then sqlite3 src/Api/data/app.db ".tables"; fi

# 5) Збірка і тести; Core без EF Core.
grep -q "EntityFrameworkCore" src/Core/Core.csproj && echo "ПОМИЛКА: EF у Core" || echo "Core без EF Core"
dotnet test
echo
echo "Запуск Api:  dotnet run --project src/Api --urls http://localhost:5080"
