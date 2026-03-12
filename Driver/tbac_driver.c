/*
 * TB Anti-Cheat - Kernel Mode Driver
 * 
 * WARNING: This is educational code only!
 * - Requires Windows Driver Kit (WDK)
 * - Requires test signing or EV certificate
 * - Can cause BSOD if used incorrectly
 * - Test in VM only!
 */

#include <ntddk.h>
#include <ntstrsafe.h>

#define DEVICE_NAME L"\\Device\\TBAntiCheat"
#define SYMBOLIC_NAME L"\\DosDevices\\TBAntiCheat"
#define IOCTL_PROTECT_PROCESS CTL_CODE(FILE_DEVICE_UNKNOWN, 0x800, METHOD_BUFFERED, FILE_ANY_ACCESS)
#define IOCTL_SCAN_PROCESS CTL_CODE(FILE_DEVICE_UNKNOWN, 0x801, METHOD_BUFFERED, FILE_ANY_ACCESS)

// Globals
PDEVICE_OBJECT g_DeviceObject = NULL;
BOOLEAN g_DriverRunning = FALSE;

// Process protection structure
typedef struct _PROCESS_PROTECTION_INFO
{
    HANDLE ProcessId;
    BOOLEAN IsProtected;
    ULONG ScanCount;
} PROCESS_PROTECTION_INFO, *PPROCESS_PROTECTION_INFO;

// Driver entry point
NTSTATUS DriverEntry(PDRIVER_OBJECT DriverObject, PUNICODE_STRING RegistryPath)
{
    NTSTATUS status;
    UNICODE_STRING deviceName, symbolicName;

    UNREFERENCED_PARAMETER(RegistryPath);

    DbgPrint("[TBAC] Driver Entry called\n");

    // Initialize device name
    RtlInitUnicodeString(&deviceName, DEVICE_NAME);

    // Create device
    status = IoCreateDevice(
        DriverObject,
        0,
        &deviceName,
        FILE_DEVICE_UNKNOWN,
        FILE_DEVICE_SECURE_OPEN,
        FALSE,
        &g_DeviceObject
    );

    if (!NT_SUCCESS(status))
    {
        DbgPrint("[TBAC] Failed to create device: 0x%X\n", status);
        return status;
    }

    // Initialize symbolic name
    RtlInitUnicodeString(&symbolicName, SYMBOLIC_NAME);

    // Create symbolic link
    status = IoCreateSymbolicLink(&symbolicName, &deviceName);

    if (!NT_SUCCESS(status))
    {
        IoDeleteDevice(g_DeviceObject);
        DbgPrint("[TBAC] Failed to create symbolic link: 0x%X\n", status);
        return status;
    }

    // Set dispatch routines
    DriverObject->MajorFunction[IRP_MJ_CREATE] = CreateClose;
    DriverObject->MajorFunction[IRP_MJ_CLOSE] = CreateClose;
    DriverObject->MajorFunction[IRP_MJ_DEVICE_CONTROL] = DeviceControl;
    DriverObject->DriverUnload = Unload;

    g_DriverRunning = TRUE;

    DbgPrint("[TBAC] TB Anti-Cheat Driver loaded successfully\n");
    DbgPrint("[TBAC] Device: %ws\n", DEVICE_NAME);
    DbgPrint("[TBAC] Symbolic Link: %ws\n", SYMBOLIC_NAME);

    return STATUS_SUCCESS;
}

// Create/Close handler
NTSTATUS CreateClose(PDEVICE_OBJECT DeviceObject, PIRP Irp)
{
    UNREFERENCED_PARAMETER(DeviceObject);
    
    Irp->IoStatus.Status = STATUS_SUCCESS;
    Irp->IoStatus.Information = 0;
    IoCompleteRequest(Irp, IO_NO_INCREMENT);
    
    return STATUS_SUCCESS;
}

// Device Control handler
NTSTATUS DeviceControl(PDEVICE_OBJECT DeviceObject, PIRP Irp)
{
    NTSTATUS status = STATUS_SUCCESS;
    PIO_STACK_LOCATION stack = IoGetCurrentIrpStackLocation(Irp);
    ULONG controlCode = stack->Parameters.DeviceIoControl.IoControlCode;
    
    UNREFERENCED_PARAMETER(DeviceObject);

    switch (controlCode)
    {
        case IOCTL_PROTECT_PROCESS:
        {
            status = HandleProtectProcess(Irp);
            break;
        }
        
        case IOCTL_SCAN_PROCESS:
        {
            status = HandleScanProcess(Irp);
            break;
        }
        
        default:
        {
            status = STATUS_INVALID_DEVICE_REQUEST;
            break;
        }
    }

    Irp->IoStatus.Status = status;
    IoCompleteRequest(Irp, IO_NO_INCREMENT);
    
    return status;
}

// Protect process handler
NTSTATUS HandleProtectProcess(PIRP Irp)
{
    PIO_STACK_LOCATION stack = IoGetCurrentIrpStackLocation(Irp);
    PPROCESS_PROTECTION_INFO pInfo = (PPROCESS_PROTECTION_INFO)Irp->AssociatedIrp.SystemBuffer;
    ULONG inputLength = stack->Parameters.DeviceIoControl.InputBufferLength;
    ULONG outputLength = stack->Parameters.DeviceIoControl.OutputBufferLength;
    
    if (inputLength < sizeof(PROCESS_PROTECTION_INFO) || 
        outputLength < sizeof(PROCESS_PROTECTION_INFO))
    {
        return STATUS_BUFFER_TOO_SMALL;
    }

    DbgPrint("[TBAC] Protect process request for PID: %lu\n", HandleToULong(pInfo->ProcessId));

    // Mark process as protected
    pInfo->IsProtected = TRUE;
    pInfo->ScanCount++;

    Irp->IoStatus.Information = sizeof(PROCESS_PROTECTION_INFO);
    
    return STATUS_SUCCESS;
}

// Scan process handler
NTSTATUS HandleScanProcess(PIRP Irp)
{
    PIO_STACK_LOCATION stack = IoGetCurrentIrpStackLocation(Irp);
    PPROCESS_PROTECTION_INFO pInfo = (PPROCESS_PROTECTION_INFO)Irp->AssociatedIrp.SystemBuffer;
    ULONG inputLength = stack->Parameters.DeviceIoControl.InputBufferLength;
    ULONG outputLength = stack->Parameters.DeviceIoControl.OutputBufferLength;
    
    if (inputLength < sizeof(PROCESS_PROTECTION_INFO) || 
        outputLength < sizeof(PROCESS_PROTECTION_INFO))
    {
        return STATUS_BUFFER_TOO_SMALL;
    }

    DbgPrint("[TBAC] Scan process request for PID: %lu\n", HandleToULong(pInfo->ProcessId));

    // Perform scan (simplified)
    pInfo->ScanCount++;

    Irp->IoStatus.Information = sizeof(PROCESS_PROTECTION_INFO);
    
    return STATUS_SUCCESS;
}

// Driver unload handler
VOID Unload(PDRIVER_OBJECT DriverObject)
{
    UNICODE_STRING symbolicName;
    
    DbgPrint("[TBAC] Driver unloading...\n");

    g_DriverRunning = FALSE;

    // Delete symbolic link
    RtlInitUnicodeString(&symbolicName, SYMBOLIC_NAME);
    IoDeleteSymbolicLink(&symbolicName);

    // Delete device
    if (g_DeviceObject != NULL)
    {
        IoDeleteDevice(g_DeviceObject);
    }

    DbgPrint("[TBAC] TB Anti-Cheat Driver unloaded\n");
}
