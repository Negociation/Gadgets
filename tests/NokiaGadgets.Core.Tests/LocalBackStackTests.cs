namespace NokiaGadgets.Core.Tests;

public sealed class LocalBackStackTests
{
    [Fact]
    public void Back_consumes_the_most_recent_handler_first()
    {
        var stack = new LocalBackStack();
        var calls = new List<string>();
        stack.Push(() => { calls.Add("page"); return true; });
        var section = stack.Push(() => { calls.Add("section"); return true; });

        Assert.True(stack.TryHandle());
        section.Dispose();
        section.Dispose();
        Assert.True(stack.TryHandle());

        Assert.Equal(new[] { "section", "page" }, calls);
    }

    [Fact]
    public void Back_continues_to_the_previous_handler_when_the_top_one_does_not_consume_it()
    {
        var stack = new LocalBackStack();
        stack.Push(() => true);
        stack.Push(() => false);

        Assert.True(stack.TryHandle());
    }

    [Fact]
    public void Back_is_left_to_the_system_when_no_handler_consumes_it()
    {
        var stack = new LocalBackStack();
        Assert.False(stack.TryHandle());

        var entry = stack.Push(() => true);
        entry.Dispose();

        Assert.False(stack.TryHandle());
        Assert.False(stack.HasHandlers);
    }

    [Fact]
    public void Handler_can_remove_itself_while_handling_back()
    {
        var stack = new LocalBackStack();
        IDisposable? entry = null;
        entry = stack.Push(() =>
        {
            entry!.Dispose();
            return true;
        });

        Assert.True(stack.TryHandle());
        Assert.False(stack.HasHandlers);
    }
}
