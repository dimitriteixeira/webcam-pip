using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.Foundation;

namespace WebcamPip
{
    /// <summary>Permite usar await em operações do Windows Runtime sem depender do SDK do Windows.</summary>
    internal static class WinRt
    {
        public static TaskAwaiter<T> GetAwaiter<T>(this IAsyncOperation<T> op)
        {
            var tcs = new TaskCompletionSource<T>();
            op.Completed = delegate(IAsyncOperation<T> o, AsyncStatus status)
            {
                if (status == AsyncStatus.Completed) tcs.TrySetResult(o.GetResults());
                else if (status == AsyncStatus.Canceled) tcs.TrySetCanceled();
                else tcs.TrySetException(o.ErrorCode);
            };
            return tcs.Task.GetAwaiter();
        }

        public static TaskAwaiter GetAwaiter(this IAsyncAction op)
        {
            var tcs = new TaskCompletionSource<bool>();
            op.Completed = delegate(IAsyncAction o, AsyncStatus status)
            {
                if (status == AsyncStatus.Completed) tcs.TrySetResult(true);
                else if (status == AsyncStatus.Canceled) tcs.TrySetCanceled();
                else tcs.TrySetException(o.ErrorCode);
            };
            return ((Task)tcs.Task).GetAwaiter();
        }
    }
}
