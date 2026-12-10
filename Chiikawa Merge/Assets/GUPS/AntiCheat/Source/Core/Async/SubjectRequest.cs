// System
using System.Collections;

// Unity
using UnityEngine;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Core.Async
{
    /// <summary>
    /// A manual monitor read. Yield it, or poll <see cref="isDone"/>, then read <see cref="subject"/>.
    /// </summary>
    /// <remarks>
    /// Same shape as a <see cref="ResourceRequest"/>: the call returns immediately, and <see cref="subject"/> is set
    /// when the read finishes.
    /// </remarks>
    public class SubjectRequest : CustomYieldInstruction
    {
        /// <summary>
        /// Whether <see cref="Complete"/> has stored <see cref="subject"/>.
        /// </summary>
        private bool completed;

        /// <summary>
        /// Gets a value indicating whether <see cref="subject"/> has been set.
        /// </summary>
        public bool isDone => this.completed;

        /// <summary>
        /// Gets the finding. Meaningful when <see cref="isDone"/> is true.
        /// </summary>
        public IWatchedSubject subject { get; private set; }

        /// <summary>
        /// Tells a coroutine to keep waiting until <see cref="isDone"/> is true.
        /// </summary>
        public override bool keepWaiting => !this.isDone;

        /// <summary>
        /// Waits until <see cref="isDone"/> is true.
        /// </summary>
        /// <returns>An enumerator the caller yields from a coroutine.</returns>
        public IEnumerator Wait()
        {
            while (!this.isDone)
            {
                yield return null;
            }
        }

        /// <summary>
        /// Stores the finding and marks the read finished. A second call is ignored.
        /// </summary>
        /// <param name="_Subject">The finding to store.</param>
        internal void Complete(IWatchedSubject _Subject)
        {
            if (this.completed)
            {
                return;
            }

            this.subject = _Subject;
            this.completed = true;
        }
    }
}
