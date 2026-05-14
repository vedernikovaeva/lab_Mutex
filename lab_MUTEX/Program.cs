using System;
using System.Runtime.InteropServices;
using System.Threading;

class WinApiMutexLab
{
    [DllImport("kernel32.dll")]
    static extern IntPtr CreateMutex(IntPtr lpMutexAttributes, bool bInitialOwner, string lpName);
    [DllImport("kernel32.dll")]
    static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);
    [DllImport("kernel32.dll")]
    static extern bool ReleaseMutex(IntPtr hMutex);

    [StructLayout(LayoutKind.Sequential)]
    public struct CRITICAL_SECTION { public IntPtr DebugInfo; public int LockCount; public int RecursionCount; public IntPtr OwningThread; public IntPtr LockSemaphore; public UIntPtr SpinCount; }

    [DllImport("kernel32.dll")]
    static extern void InitializeCriticalSection(out CRITICAL_SECTION lpCriticalSection);
    [DllImport("kernel32.dll")]
    static extern void EnterCriticalSection(ref CRITICAL_SECTION lpCriticalSection);
    [DllImport("kernel32.dll")]
    static extern void LeaveCriticalSection(ref CRITICAL_SECTION lpCriticalSection);
    [DllImport("kernel32.dll")]
    static extern void DeleteCriticalSection(ref CRITICAL_SECTION lpCriticalSection);

    const uint INFINITE = 0xFFFFFFFF;
    const uint WAIT_OBJECT_0 = 0;

    static double totalSum = 0;
    static double x = 2.0;
    static double epsilon = 0.000001;
    static int S = 8;
    static bool stopThreads = false;

    static IntPtr hMutex;
    static CRITICAL_SECTION criticalSection;

    static void Main()
    {
        hMutex = CreateMutex(IntPtr.Zero, false, "MyMutex");
        InitializeCriticalSection(out criticalSection);

        Thread threadEven = new Thread(CalculateEven);
        Thread threadOdd = new Thread(CalculateOdd);

        threadEven.Start();
        threadOdd.Start();

        Thread.Sleep(S * 1000);
        stopThreads = true;

        threadEven.Join();
        threadOdd.Join();

        Console.WriteLine($"\nФінальна сума: {totalSum}");

        DeleteCriticalSection(ref criticalSection);
    }

    static void CalculateEven()
    {
        int i = 0;
        double term;
        do
        {
            term = Math.Pow(-1, i) * (x - 1) / (4 * i - 1);

            if (WaitForSingleObject(hMutex, INFINITE) == WAIT_OBJECT_0)
            {
                totalSum += term;
                ReleaseMutex(hMutex); 
            }

            if (i % 10000 == 0) Console.WriteLine($"Even Thread: i={i}, Sum={totalSum}");
            i += 2;
        } while (Math.Abs(term) > epsilon && !stopThreads);
    }

    static void CalculateOdd()
    {
        int i = 1;
        double term;
        do
        {
            term = Math.Pow(-1, i) * (x - 1) / (4 * i - 1);

            EnterCriticalSection(ref criticalSection);
            totalSum += term;
            LeaveCriticalSection(ref criticalSection); 

            if (i % 10000 == 0) Console.WriteLine($"Odd Thread: i={i}, Sum={totalSum}");
            i += 2;
        } while (Math.Abs(term) > epsilon && !stopThreads);
    }
}