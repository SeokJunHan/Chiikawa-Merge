// System
using System.Collections;

// Test
using NUnit.Framework;

// GUPS - AntiCheat - Core
using GUPS.AntiCheat.Core.Async;
using GUPS.AntiCheat.Core.Watch;

namespace GUPS.AntiCheat.Tests
{
    /// <summary>
    /// Edit-mode tests for <see cref="SubjectRequest"/>.
    /// </summary>
    [TestFixture]
    public class SubjectRequest_Tests
    {
        /// <summary>
        /// A finding stored on a request.
        /// </summary>
        private sealed class SampleSubject : IWatchedSubject
        {
        }

        /// <summary>
        /// A new request is still waiting and has no finding.
        /// </summary>
        [Test]
        public void NewRequest_IsNotDone()
        {
            SubjectRequest var_Request = new SubjectRequest();

            Assert.IsFalse(var_Request.isDone);
            Assert.IsTrue(var_Request.keepWaiting);
            Assert.IsNull(var_Request.subject);
        }

        /// <summary>
        /// Completing stores <see cref="SubjectRequest.subject"/> and ends the wait. A second complete is ignored.
        /// </summary>
        [Test]
        public void Complete_SetsSubjectOnce()
        {
            SubjectRequest var_Request = new SubjectRequest();
            SampleSubject var_First = new SampleSubject();
            SampleSubject var_Second = new SampleSubject();

            var_Request.Complete(var_First);
            var_Request.Complete(var_Second);

            Assert.IsTrue(var_Request.isDone);
            Assert.IsFalse(var_Request.keepWaiting);
            Assert.AreSame(var_First, var_Request.subject);
        }

        /// <summary>
        /// <see cref="SubjectRequest.Wait"/> yields until <see cref="SubjectRequest.subject"/> is stored, then ends.
        /// </summary>
        [Test]
        public void Wait_YieldsUntilSubjectIsSet()
        {
            SubjectRequest var_Request = new SubjectRequest();
            SampleSubject var_Subject = new SampleSubject();
            IEnumerator var_Wait = var_Request.Wait();

            Assert.IsTrue(var_Wait.MoveNext());
            Assert.IsNull(var_Wait.Current);

            var_Request.Complete(var_Subject);

            Assert.IsFalse(var_Wait.MoveNext());
            Assert.AreSame(var_Subject, var_Request.subject);
        }

        /// <summary>
        /// <see cref="SubjectRequest.Wait"/> ends immediately when the finding is already stored.
        /// </summary>
        [Test]
        public void Wait_AlreadyDone_EndsImmediately()
        {
            SubjectRequest var_Request = new SubjectRequest();
            var_Request.Complete(new SampleSubject());

            IEnumerator var_Wait = var_Request.Wait();

            Assert.IsFalse(var_Wait.MoveNext());
        }
    }
}
