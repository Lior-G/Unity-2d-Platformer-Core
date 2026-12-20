/// <summary>
/// Named directions stored as strings. Direction.Left is "Left", Direction.Right is "Right".
/// </summary>
public static class Direction
{
    public const string Left = "Left";
    public const string Right = "Right";

    /// <summary>
    /// Returns Left or Right. Empty or unknown values become Right.
    /// </summary>
    public static string Normalize(string direction)
    {
        return direction == Left ? Left : Right;
    }

    /// <summary>
    /// True when the direction is Left.
    /// </summary>
    public static bool IsLeft(string direction)
    {
        return direction == Left;
    }

    /// <summary>
    /// Direction that matches a facing-right flag.
    /// </summary>
    public static string FromFacingRight(bool facingRight)
    {
        return facingRight ? Right : Left;
    }
}
