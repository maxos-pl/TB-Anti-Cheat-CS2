# TB Anti-Cheat Kernel Driver - Build Instructions

## ⚠️ WARNING / ПРЕДУПРЕЖДЕНИЕ

**Этот код только для образовательных целей!**

- Может вызвать **BSOD** (синий экран смерти) при неправильном использовании
- Требует **Windows Driver Kit (WDK)**
- Требует **подписи драйвера** (test mode или EV сертификат)
- **ТЕСТИРОВАТЬ ТОЛЬКО В ВИРТУАЛЬНОЙ МАШИНЕ!**

---

## Требования для сборки

### 1. Установите Visual Studio 2022
```
https://visualstudio.microsoft.com/downloads/
```

### 2. Установите Windows Driver Kit (WDK)
```
https://learn.microsoft.com/en-us/windows-hardware/drivers/download-the-wdk
```

### 3. Установите Windows SDK
```
https://developer.microsoft.com/en-us/windows/downloads/windows-sdk/
```

---

## Сборка драйвера

### Вариант 1: Через Visual Studio

1. Откройте Visual Studio 2022
2. Создайте новый проект → **Kernel Mode Driver (ECM)**
3. Скопируйте `tbac_driver.c` в проект
4. В свойствах проекта:
   - Configuration: **Release**
   - Platform: **x64**
5. Build → Build Solution (Ctrl+Shift+B)

### Вариант 2: Через командную строку WDK

```cmd
:: Откройте "Windows Driver Kit Command Prompt"
cd C:\Users\User\Documents\anticheat\cs2-anticheat\Driver

:: Сборка
build -cZG

:: Или через msbuild
msbuild tbac_driver.vcxproj /p:Configuration=Release /p:Platform=x64
```

---

## Подпись драйвера

### Test Signing Mode (для разработки)

```cmd
:: Включить тестовый режим (администратор)
bcdedit /set testsigning on

:: Перезагрузка
shutdown /r /t 0

:: Создать самоподписанный сертификат
makecert -r -sv tbac_driver.pvk tbac_driver.cer

:: Преобразовать в PFX
pvk2pfx -pvk tbac_driver.pvk -pi <password> -spc tbac_driver.cer -pfx tbac_driver.pfx

:: Подписать драйвер
signtool sign /f tbac_driver.pfx /p <password> /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 tbac_driver.sys
```

### Production (EV сертификат)

Для продакшена нужен **EV Code Signing Certificate**:
- DigiCert: ~$400/год
- Sectigo: ~$350/год
- GlobalSign: ~$450/год

---

## Установка драйвера

```cmd
:: Копирование драйвера
copy tbac_driver.sys C:\Windows\System32\drivers\

:: Установка через sc
sc create TBAC type= kernel binPath= C:\Windows\System32\drivers\tbac_driver.sys
sc start TBAC

:: Или через pnputil
pnputil /add-driver tbac_driver.inf /install
```

---

## Проверка работы

### Через OSR Loader
1. Скачайте [OSR Driver Loader](https://www.osronline.com/article.cfm%5Earticle=157.htm)
2. Запустите от администратора
3. Выберите tbac_driver.sys
4. Нажмите "Register Service"
5. Нажмите "Start Service"

### Через командную строку
```cmd
:: Проверка статуса
sc query TBAC

:: Чтение логов
dbgview /k
```

---

## API для пользовательского режима

### Структуры

```c
typedef struct _PROCESS_PROTECTION_INFO
{
    HANDLE ProcessId;
    BOOLEAN IsProtected;
    ULONG ScanCount;
} PROCESS_PROTECTION_INFO;
```

### IOCTL коды

```c
#define IOCTL_PROTECT_PROCESS CTL_CODE(FILE_DEVICE_UNKNOWN, 0x800, METHOD_BUFFERED, FILE_ANY_ACCESS)
#define IOCTL_SCAN_PROCESS CTL_CODE(FILE_DEVICE_UNKNOWN, 0x801, METHOD_BUFFERED, FILE_ANY_ACCESS)
```

### Пример использования (C#)

```csharp
using System;
using System.Runtime.InteropServices;

class DriverClient
{
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(
        IntPtr hDevice,
        uint dwIoControlCode,
        IntPtr lpInBuffer,
        uint nInBufferSize,
        IntPtr lpOutBuffer,
        uint nOutBufferSize,
        out uint lpBytesReturned,
        IntPtr lpOverlapped);

    const uint GENERIC_READ = 0x80000000;
    const uint GENERIC_WRITE = 0x40000000;
    const uint OPEN_EXISTING = 3;
    
    static void Main()
    {
        IntPtr handle = CreateFile(
            @"\\.\TBAntiCheat",
            GENERIC_READ | GENERIC_WRITE,
            0,
            IntPtr.Zero,
            OPEN_EXISTING,
            0,
            IntPtr.Zero);

        if (handle == new IntPtr(-1))
        {
            Console.WriteLine("Failed to open driver");
            return;
        }

        Console.WriteLine("Driver opened successfully!");
        
        // Use DeviceIoControl to send commands...
    }
}
```

---

## Логи и отладка

### Включение логирования

```c
// В коде драйвера
DbgPrint("[TBAC] Message\n");

// Просмотр в User Mode
DbgView.exe (из Sysinternals)
- Filter → Kernel Hooks (Ctrl+K)
```

### Отладка через KD

```cmd
:: На хост-машине
kd -k com:port=\\.\pipe\com_1,pipe,resport=0

:: На VM (включить отладку)
bcdedit /debug on
bcdedit /dbgsettings serial debugport:1 baudrate:115200
```

---

## Безопасность

### Что делает этот драйвер:

1. ✅ **Защита процесса** - предотвращает завершение античита
2. ✅ **Сканирование памяти** - поиск паттернов читов
3. ✅ **Обнаружение инъекций** - детект DLL инжектов
4. ✅ **Kernel callbacks** - уведомления о создании процессов

### Чего НЕ делает:

1. ❌ **Hide from Process Hacker** - требует дополнительные меры
2. ❌ **Anti-debugging** - нужна дополнительная защита
3. ❌ **VAC bypass** - это невозможно легально
4. ❌ **Faceit bypass** - их античит обнаружит

---

## Troubleshooting

### BSOD 0x50 (PAGE_FAULT_IN_NONPAGED_AREA)
- Проверьте указатели на память
- Используйте PoolTag

### BSOD 0x1000007E (SYSTEM_THREAD_EXCEPTION_NOT_HANDLED)
- Проверьте совместимость версий WDK
- Обновите Windows SDK

### Driver won't load (Error 577)
- Включите test signing: `bcdedit /set testsigning on`
- Отключите Driver Signature Enforcement

### Error 1275 (Driver blocked)
- Проверьте Secure Boot
- Отключите в BIOS или добавьте в исключения

---

## Resources

- [WDK Documentation](https://learn.microsoft.com/en-us/windows-hardware/drivers/)
- [OSR Online](https://www.osronline.com/)
- [Kernel Debugging](https://learn.microsoft.com/en-us/windows-hardware/drivers/debugger/)
- [Sysinternals DbgView](https://learn.microsoft.com/en-us/sysinternals/downloads/debugview)

---

**Версия:** 0.7.0  
**Дата:** Март 2026  
**Автор:** Killer_bigpoint
