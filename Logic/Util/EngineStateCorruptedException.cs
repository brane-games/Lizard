using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Lizard.Logic.Util
{
    /// <summary>
    /// Thrown by the engine's guard checks when a <see cref="Core.Position"/> or its <see cref="Core.Bitboard"/>
    /// is about to be read or written through an index or pointer that is out of range.
    /// <para></para>
    /// The board arrays are C# fixed buffers, which are not bounds checked, and the position's state is a raw
    /// pointer into native memory. Without these checks a bad index silently overwrites neighbouring fields
    /// (the <c>State</c> pointer sits 32 bytes in front of <c>bb.Pieces</c>), and the next read through that
    /// pointer is an access violation, which .NET cannot catch and which takes the whole process down.
    /// Throwing here instead turns it into an ordinary exception that the search thread catches and recovers from.
    /// </summary>
    public sealed class EngineStateCorruptedException : Exception
    {
        /// <summary>Which guard fired, e.g. "MakeMove" or "Bitboard.AddPiece".</summary>
        public string Guard { get; }

        /// <summary>The values that failed the check.</summary>
        public string Detail { get; }

        /// <summary>The FEN the search started from. Filled in by the search thread.</summary>
        public string RootFen { get; internal set; }

        /// <summary>
        /// The moves from <see cref="RootFen"/> to the position the guard fired in, in UCI notation
        /// ("0000" for a null move). Filled in by the search thread, best effort.
        /// </summary>
        public string Line { get; internal set; }

        /// <summary>Search context at the time of the failure. Filled in by the search thread.</summary>
        public string SearchContext { get; internal set; }

        public EngineStateCorruptedException(string guard, string detail)
            : base("Engine state guard failed: " + guard + " (" + detail + ")")
        {
            Guard = guard;
            Detail = detail;
        }

        /// <summary>
        /// The message with every field, for logs and telemetry.
        /// Note that <see cref="Exception.Message"/> only has the guard and detail.
        /// </summary>
        public string Describe()
        {
            return $"guard={Guard}; detail={Detail}; rootFen={RootFen ?? "?"}; line={Line ?? "?"}; {SearchContext ?? ""}";
        }

        /// <summary>
        /// Throws an <see cref="EngineStateCorruptedException"/>. Kept out of line so the guarded hot paths only
        /// pay for a compare and a branch.
        /// </summary>
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Throw(string guard, string detail)
        {
            throw new EngineStateCorruptedException(guard, detail);
        }

        /// <summary>
        /// <see cref="Throw(string, string)"/> for a square / color / piece triple. The detail string is only
        /// built once the guard has already failed.
        /// </summary>
        [DoesNotReturn]
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void ThrowPiece(string guard, int square, int color, int piece)
        {
            throw new EngineStateCorruptedException(guard, $"square={square} color={color} piece={piece}");
        }
    }
}
