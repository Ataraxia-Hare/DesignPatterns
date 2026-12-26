using DesignPatterns.Containers;

namespace DesignPatterns.Tests.Containers;

/// <summary>
/// Tests for <see cref="DefaultHandle{THandle,TDefault}"/>.
/// </summary>
public class DefaultHandleTests
{
    /// <summary>
    /// Verifies that each container starts with its own default instance.
    /// </summary>
    [Fact]
    public void Constructor_UsesDistinctDefaultPerContainer()
    {
        var container = new Container();

        Assert.NotNull(container.Default);
        Assert.Same(container.Default, container.Handle);
        Assert.True(container.IsDefault);
        Assert.NotSame(container.Default, new Container().Default);
    }

    /// <summary>
    /// Verifies that replacing the handle leaves the original default intact.
    /// </summary>
    [Fact]
    public void Handle_CustomInstance_ReplacesOnlyCurrentHandle()
    {
        var container = new Container();
        var original = container.Default;
        var replacement = new CustomHandle();

        container.Handle = replacement;

        Assert.Same(replacement, container.Handle);
        Assert.Same(original, container.Default);
        Assert.False(container.IsDefault);
    }

    /// <summary>
    /// Verifies that assigning null restores the original non-null handle.
    /// </summary>
    [Fact]
    public void Handle_Null_RestoresOriginalDefault()
    {
        var container = new Container();
        var original = container.Default;
        container.Handle = new CustomHandle();

        container.Handle = null;

        IHandle current = container.Handle;
        Assert.Same(original, current);
        Assert.Same(original, container.Default);
        Assert.True(container.IsDefault);
    }

    /// <summary>
    /// Verifies that a value-equal instance of the same type is not the original default.
    /// </summary>
    [Fact]
    public void IsDefault_TracksReferenceIdentity()
    {
        var container = new Container();
        var original = container.Default;
        var other = new StandardHandle();

        container.Handle = other;

        Assert.Same(other, container.Handle);
        Assert.Same(original, container.Default);
        Assert.False(container.IsDefault);

        container.Handle = original;
        Assert.True(container.IsDefault);
    }

    /// <summary>
    /// Verifies that construction creates one default and repeated resets never create another.
    /// </summary>
    [Fact]
    public void Reset_RepeatedCalls_ReuseSingleDefault()
    {
        var before = CountingHandle.Created;
        var container = new CountingContainer();
        Assert.Equal(before + 1, CountingHandle.Created);
        var original = container.Default;
        var replacement = new CustomHandle();

        container.Handle = replacement;
        container.Handle = null;
        container.Handle = replacement;
        container.Reset();
        Assert.Same(original, container.Handle);
        Assert.True(container.IsDefault);

        container.Reset();
        Assert.Same(original, container.Handle);
        Assert.Same(original, container.Default);
        Assert.Equal(before + 1, CountingHandle.Created);
    }

    /// <summary>
    /// Verifies that replacing, checking and restoring existing handles allocate no managed memory.
    /// </summary>
    [Fact]
    public void Handle_AfterConstruction_DoesNotAllocate()
    {
        var container = new Container();
        var replacement = new CustomHandle();
        var before = GC.GetAllocatedBytesForCurrentThread();

        container.Handle = replacement;
        var replaced = container.IsDefault;
        container.Handle = null;
        var restored = container.IsDefault;
        container.Handle = replacement;
        container.Reset();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.False(replaced);
        Assert.True(restored);
        Assert.Equal(0L, allocated);
    }

    private interface IHandle { }

    private sealed record StandardHandle : IHandle;

    private sealed class CustomHandle : IHandle { }

    private sealed class Container : DefaultHandle<IHandle, StandardHandle> { }

    private sealed class CountingContainer : DefaultHandle<IHandle, CountingHandle> { }

    private sealed class CountingHandle : IHandle
    {
        public static int Created { get; private set; }

        public CountingHandle() => Created++;
    }
}
