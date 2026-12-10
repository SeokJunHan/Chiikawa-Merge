// System
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Async;
using GUPS.AntiCheat.Core.Monitor;
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Monitor
{
    /// <summary>
    /// Abstract base class for monitors in a Unity environment.
    /// </summary>
    /// <remarks>
    /// Provides the lifecycle (start, pause, resume, stop), a manual <see cref="ForceRead"/> and
    /// <see cref="ForceReadAsync"/>, and the observer pattern from <see cref="IMonitor{TWatchedSubject}"/> for all concrete monitors.
    /// </remarks>
    /// <seealso cref="GUPS.AntiCheat.AntiCheatMonitor"/>
    public abstract class AMonitor<TWatchedSubject> : MonoBehaviour, IMonitor<TWatchedSubject>
        where TWatchedSubject : class, IWatchedSubject
    {
        // Name
        #region Name

        /// <summary>
        /// Gets the display name of the monitor.
        /// </summary>
        public abstract String Name { get; }

        #endregion

        // Lifecycle
        #region Lifecycle

        /// <summary>
        /// Whether the monitor is active and should be running (default: true).
        /// </summary>
        [SerializeField]
        [Header("General - Settings")]
        [Tooltip("A value indicating whether the monitor is active and should be running (Default: true).")]
        private bool isActive = true;

        /// <summary>
        /// Gets a value indicating whether the monitor is active and should be running.
        /// </summary>
        public bool IsActive => this.isActive;

        /// <summary>
        /// Gets a value indicating whether the monitor has been started and is currently running.
        /// </summary>
        public bool IsStarted { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the monitor is currently paused.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Starts the monitor, beginning data collection and processing.
        /// </summary>
        /// <remarks>
        /// An inactive monitor stays stopped, so <see cref="OnStart"/> does not publish.
        /// </remarks>
        public void Start()
        {
            // Guard against re-entrant or duplicate starts.
            if (this.IsStarted)
            {
                return;
            }

            // Unity calls Start even when the inspector flag is off. One-shot checks publish from OnStart,
            // so an inactive monitor must stay stopped.
            if (!this.isActive)
            {
                return;
            }

            // Flip the started flag before delegating so observers can rely on IsStarted inside OnStart.
            this.IsStarted = true;

            // Hand off to the concrete monitor to perform any custom startup work.
            this.OnStart();
        }

        /// <summary>
        /// Called when the monitor is started. Override to provide custom start behavior.
        /// </summary>
        protected virtual void OnStart()
        {

        }

        /// <summary>
        /// Pauses the monitor, temporarily suspending data collection without terminating it.
        /// </summary>
        public void Pause()
        {
            // Skip if already paused or never started; pausing a stopped monitor is a no-op.
            if (this.IsPaused)
            {
                return;
            }

            if (!this.IsStarted)
            {
                return;
            }

            // Mark as paused first so OnPause hooks observe a consistent state.
            this.IsPaused = true;

            this.OnPause();
        }

        /// <summary>
        /// Called when the monitor is paused. Override to provide custom pause behavior.
        /// </summary>
        protected virtual void OnPause()
        {

        }

        /// <summary>
        /// Resumes the monitor after a pause.
        /// </summary>
        public void Resume()
        {
            // Only a paused, started monitor can be resumed.
            if (!this.IsPaused)
            {
                return;
            }

            if (!this.IsStarted)
            {
                return;
            }

            // Clear the paused flag before invoking the resume hook.
            this.IsPaused = false;

            this.OnResume();
        }

        /// <summary>
        /// Called when the monitor is resumed. Override to provide custom resume behavior.
        /// </summary>
        protected virtual void OnResume()
        {

        }

        /// <summary>
        /// Stops the monitor and finalizes any cleanup.
        /// </summary>
        public void Stop()
        {
            // Stopping a non-started monitor is a no-op.
            if (!this.IsStarted)
            {
                return;
            }

            // Clear the started and paused flags before the stop hook so derived classes see a fully stopped state.
            this.IsStarted = false;
            this.IsPaused = false;

            this.OnStop();
        }

        /// <summary>
        /// Called when the monitor is stopped. Override to provide custom stop behavior.
        /// </summary>
        protected virtual void OnStop()
        {

        }

        /// <summary>
        /// Unity update callback; invokes <see cref="OnUpdate"/> while the monitor is started, not paused and active.
        /// </summary>
        private void Update()
        {
            // Skip the per-frame hook unless the monitor is started, not paused, and currently active.
            if (!this.IsStarted || this.IsPaused)
            {
                return;
            }

            if (!this.isActive)
            {
                return;
            }

            this.OnUpdate();
        }

        /// <summary>
        /// Called on each Unity update while the monitor is started, not paused and active. Override to implement custom update behavior.
        /// </summary>
        protected virtual void OnUpdate()
        {

        }

        /// <summary>
        /// Stops the monitor when the underlying <see cref="MonoBehaviour"/> is destroyed.
        /// </summary>
        protected virtual void OnDestroy()
        {
            // Ensure a clean shutdown if the GameObject is destroyed while the monitor is still running.
            this.Stop();
        }

        /// <summary>
        /// Notifies all subscribed observers that the monitor has completed and clears the observer list.
        /// </summary>
        public void Dispose()
        {
            // Broadcast completion over a snapshot, so an observer that unsubscribes in OnCompleted does not
            // invalidate the enumeration.
            foreach (var var_Observer in this.observers.ToArray())
            {
                if (var_Observer == null)
                {
                    continue;
                }

                var_Observer.OnCompleted();
            }

            // Drop the observer list so no further callbacks fire after disposal.
            this.observers.Clear();
        }

        #endregion

        // Force Read
        #region Force Read

        /// <summary>
        /// Guards <see cref="ForceRead"/> and <see cref="ForceReadAsync"/> against calling each other.
        /// </summary>
        private int readDepth;

        /// <summary>
        /// Longest time <see cref="ForceRead"/> blocks while <see cref="SubjectRequest.isDone"/> is still false, in seconds.
        /// </summary>
        protected const double ForceReadTimeoutSeconds = 10d;

        /// <summary>
        /// Runs this monitor's check and returns the finding. Does not notify observers.
        /// </summary>
        /// <remarks>
        /// An immediate check overrides this and returns the subject. This base calls <see cref="ForceReadAsync"/> and,
        /// when that request is not done yet, blocks until <see cref="SubjectRequest.subject"/> is set or
        /// <see cref="ForceReadTimeoutSeconds"/> seconds have passed. The finding is the same kind of subject this
        /// monitor publishes. Detectors and cheating events stay on the automatic path.
        /// </remarks>
        /// <returns>The finding, or <c>null</c> when the request is still waiting after the timeout.</returns>
        public virtual IWatchedSubject ForceRead()
        {
            if (this.readDepth > 0)
            {
                return null;
            }

            this.readDepth++;

            try
            {
                SubjectRequest var_Request = this.ForceReadAsync();

                if (var_Request == null)
                {
                    return null;
                }

                Stopwatch var_Wait = Stopwatch.StartNew();

                while (!var_Request.isDone && var_Wait.Elapsed.TotalSeconds < ForceReadTimeoutSeconds)
                {
                    if (!this.WaitForForceRead())
                    {
                        break;
                    }
                }

                return var_Request.subject;
            }
            finally
            {
                this.readDepth--;
            }
        }

        /// <summary>
        /// Waits one short slice while <see cref="ForceRead"/> is blocked on a request that is not done yet.
        /// </summary>
        /// <returns><c>false</c> to stop waiting before <see cref="ForceReadTimeoutSeconds"/> elapses.</returns>
        protected virtual bool WaitForForceRead()
        {
            Thread.Sleep(1);

            return true;
        }

        /// <summary>
        /// Starts this monitor's check and returns a request that is filled when it finishes. Does not notify observers.
        /// </summary>
        /// <remarks>
        /// An immediate check is <see cref="SubjectRequest.isDone"/> before this call returns, because this method calls
        /// <see cref="ForceRead"/>. A check that has to wait overrides this method and completes the request when it
        /// finishes. <see cref="ForceRead"/> then blocks for at most <see cref="ForceReadTimeoutSeconds"/> seconds.
        /// Yield the request, or poll <see cref="SubjectRequest.isDone"/>, then read
        /// <see cref="SubjectRequest.subject"/>.
        /// </remarks>
        /// <returns>The read request. <see cref="SubjectRequest.subject"/> is set when the check finishes.</returns>
        public virtual SubjectRequest ForceReadAsync()
        {
            if (this.readDepth > 0)
            {
                return CompletedRead(null);
            }

            this.readDepth++;

            try
            {
                return CompletedRead(this.ForceRead());
            }
            finally
            {
                this.readDepth--;
            }
        }

        /// <summary>
        /// Returns a request whose finding is already stored.
        /// </summary>
        /// <param name="_Subject">The finding.</param>
        /// <returns>A request with <see cref="SubjectRequest.isDone"/> already true.</returns>
        protected static SubjectRequest CompletedRead(IWatchedSubject _Subject)
        {
            SubjectRequest var_Request = new SubjectRequest();

            var_Request.Complete(_Subject);

            return var_Request;
        }

        #endregion

        // Observable
        #region Observable

        /// <summary>
        /// The observers subscribed to the monitor.
        /// </summary>
        private List<IObserver<TWatchedSubject>> observers = new List<IObserver<TWatchedSubject>>();

        /// <summary>
        /// Subscribes an observer to receive notifications from the monitor.
        /// </summary>
        /// <param name="_Observer">The observer to subscribe.</param>
        /// <returns>An <see cref="IDisposable"/> that unsubscribes the observer when disposed.</returns>
        public IDisposable Subscribe(IObserver<TWatchedSubject> _Observer)
        {
            // De-duplicate; subscribing the same observer twice would cause double notifications.
            if (!this.observers.Contains(_Observer))
            {
                this.observers.Add(_Observer);
            }

            // Return a handle so the caller can detach without exposing the observer list.
            return new Unsubscriber(this.observers, _Observer);
        }

        /// <summary>
        /// Notifies all subscribed observers with the provided watched subject.
        /// </summary>
        /// <param name="_Subject">The watched subject to forward to observers.</param>
        public void Notify(TWatchedSubject _Subject)
        {
            // Fan the subject out over a snapshot, so an observer that subscribes or unsubscribes inside its callback
            // does not invalidate the enumeration. Observers are strong references; a destroyed MonoBehaviour must
            // dispose its subscription, since the interface null check does not see Unity's fake null.
            foreach (var var_Observer in this.observers.ToArray())
            {
                if (var_Observer == null)
                {
                    continue;
                }

                var_Observer.OnNext(_Subject);
            }
        }

        /// <summary>
        /// Disposable that unsubscribes a single observer from the monitor.
        /// </summary>
        private class Unsubscriber : IDisposable
        {
            private List<IObserver<TWatchedSubject>> observers;
            private IObserver<TWatchedSubject> observer;

            /// <summary>
            /// Initializes a new instance of the <see cref="Unsubscriber"/> class.
            /// </summary>
            /// <param name="observers">The observer list to remove from on dispose.</param>
            /// <param name="observer">The observer to unsubscribe.</param>
            public Unsubscriber(List<IObserver<TWatchedSubject>> observers, IObserver<TWatchedSubject> observer)
            {
                this.observers = observers;
                this.observer = observer;
            }

            /// <summary>
            /// Removes the observer from the observer list.
            /// </summary>
            public void Dispose()
            {
                // Remove only if the observer is still registered; safe to call multiple times.
                if (this.observer != null && this.observers.Contains(this.observer))
                {
                    this.observers.Remove(this.observer);
                }
            }
        }

        #endregion
    }
}
