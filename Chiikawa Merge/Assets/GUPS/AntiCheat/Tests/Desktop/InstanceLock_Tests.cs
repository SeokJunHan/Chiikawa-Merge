// System
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Test
using NUnit.Framework;

// GUPS - AntiCheat
using GUPS.AntiCheat.Detector;
using GUPS.AntiCheat.Detector.Desktop;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for the desktop instance lock: the token, the cheat-type mapping, and cross-process exclusion.
    /// </summary>
    [TestFixture]
    public class InstanceLock_Tests
    {
        private const String HolderScriptPath = "/tmp/gups-anticheat-flock-holder.py";

        /// <summary>
        /// Drops a lock left behind by a failed case so the next case starts clear.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            InstanceLock.ReleaseAll();
        }

        /// <summary>
        /// The same company and product always hash to the same token, and a different product does not.
        /// </summary>
        [Test]
        public void BuildToken_Is_Stable_And_Changes_With_The_Product()
        {
            String var_Token = InstanceLock.BuildToken("Pear", "Skirmish");

            Assert.AreEqual(var_Token, InstanceLock.BuildToken("Pear", "Skirmish"));
            Assert.AreNotEqual(var_Token, InstanceLock.BuildToken("Pear", "Coop"));
            Assert.AreEqual(16, var_Token.Length);
        }

        /// <summary>
        /// A game with no company or product name still gets a token, and it is not the token of a named game.
        /// </summary>
        [Test]
        public void BuildToken_Empty_Names_Still_Produce_A_Token()
        {
            String var_Token = InstanceLock.BuildToken(null, null);

            Assert.IsFalse(String.IsNullOrEmpty(var_Token));
            Assert.AreEqual(16, var_Token.Length);
            Assert.AreEqual(var_Token, InstanceLock.BuildToken(String.Empty, String.Empty));
            Assert.AreNotEqual(var_Token, InstanceLock.BuildToken("Pear", String.Empty));
        }

        /// <summary>
        /// A second copy is its own cheat type, ahead of the virtual-machine range that shares the same status.
        /// </summary>
        [Test]
        public void MultipleInstances_Maps_To_Its_Own_Cheat_Type()
        {
            DesktopCheatingDetectionStatus var_Status = new DesktopCheatingDetectionStatus(
                0.05f,
                400,
                EDesktopCheatingType.MULTIPLE_INSTANCES,
                "Another copy of this game is already running on this machine.");

            Assert.AreEqual(ECheatType.MultipleInstances, var_Status.CheatType);
        }

        /// <summary>
        /// Existing desktop evidence still maps to mod loader, debugger, and virtual environment.
        /// </summary>
        [Test]
        public void Existing_Desktop_Types_Keep_Their_Cheat_Type()
        {
            Assert.AreEqual(ECheatType.Unknown, this.CheatType(EDesktopCheatingType.UNKNOWN));
            Assert.AreEqual(ECheatType.ModLoader, this.CheatType(EDesktopCheatingType.MOD_LOADER_ASSEMBLY));
            Assert.AreEqual(ECheatType.ModLoader, this.CheatType(EDesktopCheatingType.MOD_LOADER_FILE));
            Assert.AreEqual(ECheatType.ModLoader, this.CheatType(EDesktopCheatingType.MOD_LOADER_INJECTOR));
            Assert.AreEqual(ECheatType.Debugger, this.CheatType(EDesktopCheatingType.DEBUGGER_USER_MODE));
            Assert.AreEqual(ECheatType.Debugger, this.CheatType(EDesktopCheatingType.DEBUGGER_KERNEL_MODE));
            Assert.AreEqual(ECheatType.Debugger, this.CheatType(EDesktopCheatingType.DEBUGGER_REMOTE));
            Assert.AreEqual(ECheatType.VirtualEnvironment, this.CheatType(EDesktopCheatingType.VIRTUAL_MACHINE_BIOS));
            Assert.AreEqual(ECheatType.VirtualEnvironment, this.CheatType(EDesktopCheatingType.VIRTUAL_MACHINE_MAC));
            Assert.AreEqual(ECheatType.VirtualEnvironment, this.CheatType(EDesktopCheatingType.VIRTUAL_MACHINE_HYPERVISOR_BIT));
            Assert.AreEqual(ECheatType.VirtualEnvironment, this.CheatType(EDesktopCheatingType.VIRTUAL_MACHINE_PROCESS));
        }

        /// <summary>
        /// The process that holds the lock can take it again. Releasing it lets the next acquire succeed.
        /// </summary>
        [Test]
        public void Holder_Can_Acquire_Again_And_Release_Lets_The_Next_Succeed()
        {
            String var_Token = this.UniqueToken();

            Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Token));
            Assert.AreEqual(InstanceLock.AcquireResult.AlreadyHeld, InstanceLock.TryAcquire(var_Token));

            InstanceLock.Release();

            Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Token));
        }

        /// <summary>
        /// A second caller in this process shares the lock. Dropping one caller leaves the other holding it.
        /// </summary>
        [Test]
        public void Second_Owner_In_This_Process_Shares_The_Lock()
        {
            String var_Token = this.UniqueToken();

            Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Token, "detector-a"));
            Assert.AreEqual(InstanceLock.AcquireResult.AlreadyHeld, InstanceLock.TryAcquire(var_Token, "detector-b"));

            InstanceLock.Release("detector-a");

            Assert.AreEqual(InstanceLock.AcquireResult.AlreadyHeld, InstanceLock.TryAcquire(var_Token, "detector-b"));

            InstanceLock.Release("detector-b");

            Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Token, "detector-c"));
        }

        /// <summary>
        /// On Linux and macOS a child process holds the file lock, and this process cannot take it.
        /// On Windows a second thread loses the named mutex while this thread owns it.
        /// </summary>
        [Test]
        public void Another_Copy_Cannot_Take_The_Lock()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                this.AssertOtherThreadLosesTheMutex();
                return;
            }

            this.AssertOtherProcessHoldsTheFileLock();
        }

        /// <summary>
        /// A child holding one game's file does not block a different game.
        /// </summary>
        [Test]
        public void A_Different_Game_Is_Not_Blocked()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                Assert.Ignore("Different mutex names do not contend. The Unix case covers a second process.");
            }

            String var_Held = this.UniqueToken();
            String var_Other = this.UniqueToken();
            Process var_Child = this.StartHolder(InstanceLock.RendezvousPath(var_Held));

            try
            {
                this.WaitUntilHeld(var_Child, var_Held);
                Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Other));
            }
            finally
            {
                this.StopHolder(var_Child);
            }
        }

        /// <summary>
        /// Maps one desktop type through <see cref="DesktopCheatingDetectionStatus"/>.
        /// </summary>
        /// <param name="_Type">Desktop evidence type.</param>
        /// <returns>The cheat type reported to the monitor.</returns>
        private ECheatType CheatType(EDesktopCheatingType _Type)
        {
            return new DesktopCheatingDetectionStatus(0f, 1, _Type, String.Empty).CheatType;
        }

        /// <summary>
        /// A token that no other test or game is using.
        /// </summary>
        /// <returns>The lock token.</returns>
        private String UniqueToken()
        {
            return InstanceLock.BuildToken("GUPS.AntiCheat.Tests", Guid.NewGuid().ToString("N"));
        }

        /// <summary>
        /// While this thread owns the mutex, another thread's wait must fail.
        /// </summary>
        private void AssertOtherThreadLosesTheMutex()
        {
            String var_Token = this.UniqueToken();
            Assert.AreEqual(InstanceLock.AcquireResult.Acquired, InstanceLock.TryAcquire(var_Token));

            bool var_Acquired = true;
            Exception var_Error = null;
            Thread var_Thread = new Thread(() =>
            {
                try
                {
                    using (Mutex var_Mutex = new Mutex(false, InstanceLock.HeldMutexName))
                    {
                        var_Acquired = var_Mutex.WaitOne(0);
                        if (var_Acquired)
                        {
                            var_Mutex.ReleaseMutex();
                        }
                    }
                }
                catch (Exception var_Exception)
                {
                    var_Error = var_Exception;
                }
            });

            var_Thread.Start();
            Assert.IsTrue(var_Thread.Join(2000), "The other thread did not finish.");
            Assert.IsNull(var_Error, var_Error != null ? var_Error.ToString() : null);
            Assert.IsFalse(var_Acquired);
        }

        /// <summary>
        /// A child holds the rendezvous file. This process must observe that hold.
        /// </summary>
        private void AssertOtherProcessHoldsTheFileLock()
        {
            String var_Token = this.UniqueToken();
            Process var_Child = this.StartHolder(InstanceLock.RendezvousPath(var_Token));

            try
            {
                this.WaitUntilHeld(var_Child, var_Token);
            }
            finally
            {
                this.StopHolder(var_Child);
            }
        }

        /// <summary>
        /// Retries until <paramref name="_Token"/> is held by the child, or the child exits.
        /// </summary>
        /// <param name="_Child">Process holding the file lock.</param>
        /// <param name="_Token">Token whose rendezvous file the child locks.</param>
        private void WaitUntilHeld(Process _Child, String _Token)
        {
            InstanceLock.AcquireResult var_Result = InstanceLock.AcquireResult.Acquired;

            for (int var_Attempt = 0; var_Attempt < 50; var_Attempt++)
            {
                if (_Child.HasExited)
                {
                    Assert.Fail("The lock holder exited early: " + this.ReadError(_Child));
                }

                var_Result = InstanceLock.TryAcquire(_Token);
                if (var_Result == InstanceLock.AcquireResult.HeldByAnotherProcess)
                {
                    return;
                }

                InstanceLock.ReleaseAll();
                Thread.Sleep(20);
            }

            Assert.AreEqual(InstanceLock.AcquireResult.HeldByAnotherProcess, var_Result);
        }

        /// <summary>
        /// Starts a python process that holds an exclusive flock until it is stopped.
        /// </summary>
        /// <param name="_Path">Rendezvous file to lock.</param>
        /// <returns>The running holder.</returns>
        private Process StartHolder(String _Path)
        {
            String var_Python = this.PythonPath();
            if (var_Python == null)
            {
                Assert.Ignore("python3 is not installed, so the cross-process flock case cannot run.");
            }

            File.WriteAllText(HolderScriptPath,
                "import fcntl, time, sys\n" +
                "handle = open(sys.argv[1], 'a+')\n" +
                "fcntl.flock(handle.fileno(), fcntl.LOCK_EX)\n" +
                "time.sleep(30)\n");

            ProcessStartInfo var_Start = new ProcessStartInfo
            {
                FileName = var_Python,
                Arguments = HolderScriptPath + " " + _Path,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            Process var_Process = Process.Start(var_Start);
            Assert.IsNotNull(var_Process, "The lock holder did not start.");
            return var_Process;
        }

        /// <summary>
        /// Stops the holder so the flock is released with that process.
        /// </summary>
        /// <param name="_Child">Process started by <see cref="StartHolder"/>.</param>
        private void StopHolder(Process _Child)
        {
            if (_Child == null)
            {
                return;
            }

            try
            {
                if (!_Child.HasExited)
                {
                    _Child.Kill();
                    _Child.WaitForExit(2000);
                }
            }
            catch (Exception)
            {
                // The holder is already gone. The next case uses a different token.
            }
            finally
            {
                _Child.Dispose();
            }
        }

        /// <summary>
        /// Reads stderr without blocking when the process is still running.
        /// </summary>
        /// <param name="_Child">Holder process.</param>
        /// <returns>The error text, or an empty string.</returns>
        private String ReadError(Process _Child)
        {
            try
            {
                return _Child.StandardError.ReadToEnd();
            }
            catch (Exception)
            {
                return String.Empty;
            }
        }

        /// <summary>
        /// Finds python3, or returns <c>null</c> when this machine cannot start the holder.
        /// </summary>
        /// <returns>The python path, or <c>null</c>.</returns>
        private String PythonPath()
        {
            if (File.Exists("/usr/bin/python3"))
            {
                return "/usr/bin/python3";
            }

            if (File.Exists("/usr/local/bin/python3"))
            {
                return "/usr/local/bin/python3";
            }

            return null;
        }
    }
}
