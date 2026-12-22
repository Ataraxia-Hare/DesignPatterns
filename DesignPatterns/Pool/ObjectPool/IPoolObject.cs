namespace DesignPatterns.Pool
{
    /// <summary>Defines how an object prepares for reuse by another borrower.</summary>
    public interface IPoolObject
    {
        /// <summary>Clears borrower-specific state and leaves the object ready for reuse.</summary>
        void Reset();
    }
}
