using System;
using System.Threading;
using System.Threading.Tasks;

namespace TBAntiCheat.Demo
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║         TB Anti-Cheat v0.6.0 - Demo Application          ║");
            Console.WriteLine("║              Counter-Strike 2 Anti-Cheat                 ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            // Показываем меню
            await ShowMenuAsync();
        }

        static async Task ShowMenuAsync()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("┌─────────────────────────────────────────────────────────┐");
                Console.WriteLine("│                    ГЛАВНОЕ МЕНЮ                         │");
                Console.WriteLine("├─────────────────────────────────────────────────────────┤");
                Console.WriteLine("│  1. Запустить симуляцию работы античита                │");
                Console.WriteLine("│  2. Открыть веб-панель (в браузере)                    │");
                Console.WriteLine("│  3. Показать информацию о проекте                      │");
                Console.WriteLine("│  4. Инструкция по установке на сервер                  │");
                Console.WriteLine("│  5. Выход                                              │");
                Console.WriteLine("└─────────────────────────────────────────────────────────┘");
                Console.Write("\nВыберите действие (1-5): ");

                var key = Console.ReadKey();
                Console.WriteLine();

                switch (key.KeyChar)
                {
                    case '1':
                        await RunSimulationAsync();
                        break;
                    case '2':
                        OpenWebPanel();
                        break;
                    case '3':
                        ShowInfo();
                        break;
                    case '4':
                        ShowInstallationGuide();
                        break;
                    case '5':
                        Console.WriteLine("\nДо свидания!");
                        Thread.Sleep(1000);
                        return;
                    default:
                        Console.WriteLine("Неверный ввод, попробуйте снова.");
                        break;
                }
            }
        }

        static async Task RunSimulationAsync()
        {
            Console.WriteLine();
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("                    СИМУЛЯЦИЯ РАБОТЫ АНТИЧИТА");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine();

            var random = new Random();
            var players = new[] { "Player1", "Cheater666", "LegitPlayer", "Hacker123", "ProGamer" };
            var modules = new[] { "Aimbot", "BunnyHop", "Triggerbot", "Spinbot", "NoRecoil" };

            Console.WriteLine("[TBAC] Запуск симуляции...");
            Console.WriteLine("[TBAC] Мониторинг игроков:");
            Console.WriteLine();

            for (int i = 0; i < 15; i++)
            {
                Thread.Sleep(800);

                // Симуляция событий
                int eventType = random.Next(0, 100);

                if (eventType < 30)
                {
                    // Обычное событие
                    var player = players[random.Next(players.Length)];
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [TBAC] {player} играет нормально ✓");
                }
                else if (eventType < 70)
                {
                    // Подозрительное событие
                    var player = players[random.Next(players.Length)];
                    var module = modules[random.Next(modules.Length)];
                    var value = random.Next(25, 60);
                    
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [TBAC] ⚠️ {player}: подозрение на {module} ({value}°)");
                    Console.ResetColor();
                }
                else
                {
                    // Обнаружение чита
                    var cheater = players[random.Next(players.Length)];
                    var module = modules[random.Next(modules.Length)];
                    
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [TBAC] 🚨 CHEATER DETECTED! {cheater} использует {module}!");
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [TBAC] Действие: БАН игрока {cheater}");
                    Console.ResetColor();
                }

                // Показываем статус веб-панели
                if (i % 5 == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [TBAC] 📊 Веб-панель доступна: http://localhost:8080");
                    Console.ResetColor();
                }
            }

            Console.WriteLine();
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("Симуляция завершена. Для реальной работы установите плагин на CS2 сервер.");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
        }

        static void OpenWebPanel()
        {
            Console.WriteLine();
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("                    ВЕБ-ПАНЕЛЬ УПРАВЛЕНИЯ");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("📍 Открываем веб-панель в браузере...");
            Console.WriteLine();
            Console.WriteLine("URL: http://localhost:8080");
            Console.WriteLine("Пароль по умолчанию: admin");
            Console.WriteLine();

            try
            {
                // Открываем браузер
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "http://localhost:8080",
                    UseShellExecute = true
                });
                Console.WriteLine("✓ Браузер открыт!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка: {ex.Message}");
                Console.WriteLine("Откройте браузер вручную и перейдите на http://localhost:8080");
            }

            Console.WriteLine();
            Console.WriteLine("Примечание: Веб-панель работает только когда CS2 сервер запущен.");
        }

        static void ShowInfo()
        {
            Console.WriteLine();
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("                    ИНФОРМАЦИЯ О ПРОЕКТЕ");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("📦 Название:     TB Anti-Cheat");
            Console.WriteLine("🏷️ Версия:       0.6.0");
            Console.WriteLine("👤 Автор:        Killer_bigpoint");
            Console.WriteLine("🎮 Платформа:    Counter-Strike 2");
            Console.WriteLine("🔧 Фреймворк:    CounterStrikeSharp + .NET 8.0");
            Console.WriteLine();
            Console.WriteLine("📋 Модули античита:");
            Console.WriteLine("   ✓ Aimbot         - Детекция аимбота");
            Console.WriteLine("   ✓ BunnyHop       - Авто-прыжки");
            Console.WriteLine("   ✓ Triggerbot     - Мгновенная реакция");
            Console.WriteLine("   ✓ Spinbot        - Быстрая ротация");
            Console.WriteLine("   ✓ NoRecoil       - Отсутствие отдачи");
            Console.WriteLine("   ✓ Wallbang       - Стрельба сквозь стены");
            Console.WriteLine("   ✓ RapidFire      - Скорострельность");
            Console.WriteLine("   ✓ UntrustedAngles - Недоверенные углы");
            Console.WriteLine();
            Console.WriteLine("🌐 Веб-панель:");
            Console.WriteLine("   • Дашборд со статистикой");
            Console.WriteLine("   • Мониторинг игроков");
            Console.WriteLine("   • История детекций и банов");
            Console.WriteLine("   • Настройка модулей");
            Console.WriteLine();
            Console.WriteLine("📦 GitHub: https://github.com/killerbigpoint/cs2-anticheat");
            Console.WriteLine();
        }

        static void ShowInstallationGuide()
        {
            Console.WriteLine();
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine("                    ИНСТРУКЦИЯ ПО УСТАНОВКЕ");
            Console.WriteLine("═══════════════════════════════════════════════════════════");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 1: Установите .NET 8.0 SDK");
            Console.WriteLine("   Скачать: https://dotnet.microsoft.com/download/dotnet/8.0");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 2: Установите CounterStrikeSharp");
            Console.WriteLine("   Скачать: https://github.com/roflmuffin/CounterStrikeSharp/releases");
            Console.WriteLine("   Распаковать в: game/csgo/addons/counterstrikesharp/");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 3: Установите античит");
            Console.WriteLine("   Скопируйте папку TBAntiCheat в:");
            Console.WriteLine("   game/csgo/addons/counterstrikesharp/plugins/");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 4: Запустите сервер");
            Console.WriteLine("   ./srcds_run -game csgo +map de_mirage");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 5: Проверьте загрузку");
            Console.WriteLine("   В консоли сервера: css_plugins list");
            Console.WriteLine();
            Console.WriteLine("📋 ШАГ 6: Откройте веб-панель");
            Console.WriteLine("   В браузере: http://localhost:8080");
            Console.WriteLine("   Пароль: admin");
            Console.WriteLine();
            Console.WriteLine("📖 Полная документация: README.md");
            Console.WriteLine();
        }
    }
}
