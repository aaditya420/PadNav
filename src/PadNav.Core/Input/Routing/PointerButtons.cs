namespace PadNav.Core.Input.Routing;

/// <summary>Mirrors controller buttons onto mouse buttons and remembers what is held, so it can always be released.</summary>
public sealed class PointerButtons
{
    private readonly IInputSink _sink;
    private readonly bool[] _down = new bool[3];

    public PointerButtons(IInputSink sink) => _sink = sink;

    public bool IsDown(MouseButton button) => _down[(int)button];

    public void Press(MouseButton button)
    {
        if (_down[(int)button])
        {
            return;
        }

        _sink.SetMouseButton(button, down: true);
        _down[(int)button] = true;
    }

    public void Release(MouseButton button)
    {
        if (!_down[(int)button])
        {
            return;
        }

        _sink.SetMouseButton(button, down: false);
        _down[(int)button] = false;
    }

    /// <summary>Press on the frame the pad button goes down, release when it comes up (so holding drags).</summary>
    public void Mirror(in InputFrame frame, Btn padButton, MouseButton button)
    {
        if (frame.WasPressed(padButton))
        {
            Press(button);
        }

        if (frame.WasReleased(padButton))
        {
            Release(button);
        }
    }

    public void ReleaseAll()
    {
        Release(MouseButton.Left);
        Release(MouseButton.Right);
        Release(MouseButton.Middle);
    }
}
